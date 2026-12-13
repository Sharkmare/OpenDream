using OpenDreamRuntime.Procs;
using OpenDreamRuntime.Rendering;
using OpenDreamShared.Dream;
using Robust.Shared.Map;

namespace OpenDreamRuntime.Objects.Types;

[Virtual]
public class DreamObjectMovable : DreamObjectAtom {
    /// <summary>The entity that shows this movable to clients, created the first time something asks for it</summary>
    public EntityUid Entity => HasEntity ? _entity : CreateEntity();
    public bool HasEntity => _entity.IsValid();
    public DMISpriteComponent? SpriteComponent { get; private set; }
    public ImmutableAppearance? Appearance { get; private set; }
    public DreamObjectAtom? Loc;

    public Vector2i Position => Loc switch {
        DreamObjectTurf turf => (turf.X, turf.Y),
        DreamObjectMovable movable => movable.Position,
        DreamObjectArea area when FindAreaTurf(area) is { } turf => (turf.X, turf.Y),
        _ => (0, 0)
    };

    public int X => Position.X;
    public int Y => Position.Y;

    public int Z => Loc switch {
        DreamObjectTurf turf => turf.Z,
        DreamObjectMovable movable => movable.Z,
        DreamObjectArea area when FindAreaTurf(area) is { } turf => turf.Z,
        _ => 0
    };

    /// <summary>The movables whose loc is this one, in the order they arrived</summary>
    public IReadOnlyList<DreamObjectMovable> ContentsInOrder => (IReadOnlyList<DreamObjectMovable>?)_children ?? Array.Empty<DreamObjectMovable>();

    private EntityUid _entity;
    private TileBounds? _tileBounds;
    private List<DreamObjectMovable>? _children;
    private MovableContentsList? _contents;
    private string? _screenLoc;

    private string? ScreenLoc {
        get => _screenLoc;
        set => SetScreenLoc(value);
    }

    public DreamObjectParticles? Particles {
        get;
        set {
            if(field == value)
                return;

            if(field is not null) {
                field.DecRef();
                field.RemoveOwner(this);
            }

            field = value;

            if(value is not null) {
                value.AddOwner(this);
                value.IncRef();
            }
        }
    }

    public DreamObjectMovable(DreamObjectDefinition objectDefinition) : base(objectDefinition) {
        Appearance = AtomManager.GetImmutableAppearanceFromDefinition(ObjectDefinition);
    }

    public override void Initialize(DreamProcArguments args) {
        base.Initialize(args);

        ObjectDefinition.Variables["screen_loc"].TryGetValueAsString(out var screenLoc);
        ScreenLoc = screenLoc;

        if (HasEntity)
            SetEntityMetaData();

        foreach (var boundVar in BoundVarNames) {
            if (ObjectDefinition.Variables.TryGetValue(boundVar, out var boundValue) && !boundValue.IsNull)
                SetBound(boundVar, boundValue);
        }

        args.GetArgument(0).TryGetValueAsDreamObject<DreamObjectAtom>(out var loc);
        SetLoc(loc); //loc is set before /New() is ever called
    }

    protected override void HandleDeletion() {
        SetLoc(null);
        WalkManager.StopWalks(this);
        Particles = null;
        if (HasEntity)
            AtomManager.DeleteMovableEntity(this);

        if (_contents != null) {
            _contents.DecRef();
            _contents.Delete();
        }

        base.HandleDeletion();
    }

    /// <summary>Stores a new appearance, and shows it to clients if this movable has an entity</summary>
    public void SetAppearance(ImmutableAppearance appearance, bool dirty = true) {
        Appearance = appearance;
        if (HasEntity)
            AtomManager.SetSpriteAppearance((_entity, SpriteComponent!), appearance, dirty);
    }

    protected override bool TryGetVar(string varName, out DreamValue value) {
        switch (varName) {
            case "x":
                value = new((Loc as DreamObjectTurf)?.X ?? 0);
                return true;
            case "y":
                value = new((Loc as DreamObjectTurf)?.Y ?? 0);
                return true;
            case "z":
                value = new((Loc as DreamObjectTurf)?.Z ?? 0);
                return true;
            case "loc":
                Loc?.IncRef();
                value = new(Loc);
                return true;
            case "bound_x":
                value = new(_tileBounds?.X ?? 0);
                return true;
            case "bound_y":
                value = new(_tileBounds?.Y ?? 0);
                return true;
            case "bound_width":
                value = new(_tileBounds?.Width ?? DreamManager.WorldInstance.IconSize);
                return true;
            case "bound_height":
                value = new(_tileBounds?.Height ?? DreamManager.WorldInstance.IconSize);
                return true;
            case "screen_loc":
                value = (ScreenLoc != null) ? new(ScreenLoc) : DreamValue.Null;
                return true;
            case "contents":
                _contents ??= new MovableContentsList(ObjectTree.List.ObjectDefinition, this);
                _contents.IncRef();
                value = new(_contents);
                return true;
            case "locs":
                DreamList locs = ObjectTree.CreateList();
                if (Loc is DreamObjectTurf locTurf) {
                    foreach (var coveredTurf in GetCoveredTurfs(locTurf))
                        locs.Add(new(coveredTurf));
                } else if (Loc != null) {
                    locs.Add(new(Loc));
                }

                value = new DreamValue(locs);
                return true;
            case "particles":
                Particles?.IncRef();
                value = new(Particles);
                return true;
            default:
                return base.TryGetVar(varName, out value);
        }
    }

    protected override void SetVar(string varName, DreamValue value) {
        switch (varName) {
            case "x":
            case "y":
            case "z": {
                var turf = Loc as DreamObjectTurf;
                int x = (varName == "x") ? value.MustGetValueAsInteger() : turf?.X ?? 1;
                int y = (varName == "y") ? value.MustGetValueAsInteger() : turf?.Y ?? 1;
                int z = (varName == "z") ? value.MustGetValueAsInteger() : turf?.Z ?? 1;

                DreamMapManager.TryGetTurfAt((x, y), z, out var newLoc);
                SetLoc(newLoc);
                break;
            }
            case "loc": {
                if (!value.TryGetValueAsDreamObject<DreamObjectAtom>(out var newLoc) && !value.IsNull)
                    throw new DMException($"Invalid loc {value}");

                SetLoc(newLoc);
                break;
            }
            case "name":
            case "desc": {
                base.SetVar(varName, value); // Let DreamObjectAtom do its own name/desc handling

                if (!HasEntity)
                    break;

                if (varName == "name") {
                    MetaDataSystem?.SetEntityName(_entity, GetDisplayName());
                } else {
                    value.TryGetValueAsString(out string? valueStr);

                    MetaDataSystem?.SetEntityDescription(_entity, valueStr ?? string.Empty);
                }

                break;
            }
            case "screen_loc":
                value.TryGetValueAsString(out var screenLoc);

                ScreenLoc = screenLoc;
                break;
            case "particles":
                value.TryGetValueAsDreamObject<DreamObjectParticles>(out var particles);

                Particles = particles;
                break;
            case "bound_x":
            case "bound_y":
            case "bound_width":
            case "bound_height":
                SetBound(varName, value);
                UpdateCoveredTurfs();
                break;
            default:
                base.SetVar(varName, value);
                break;
        }
    }

    public void SetLoc(DreamObjectAtom? loc) {
        var oldLoc = Loc;
        var oldTurf = oldLoc is DreamObjectArea oldArea ? FindAreaTurf(oldArea) : oldLoc as DreamObjectTurf;

        loc?.IncRef();
        Loc?.DecRef();
        (oldLoc as DreamObjectMovable)?.RemoveChild(this);
        Loc = loc;
        (loc as DreamObjectMovable)?.AddChild(this);
        if (TransformSystem == null)
            return;

        oldTurf?.Cell.Movables.Remove(this);

        var target = loc is DreamObjectArea area ? FindAreaTurf(area) : loc;
        switch (target) {
            case DreamObjectTurf turf:
                turf.Cell.Movables.Add(this);
                if (oldLoc is null)
                    IncRef();
                break;
            case DreamObjectMovable:
                if (oldLoc is null)
                    IncRef();
                break;
            case null:
                if (oldLoc is not null)
                    DecRef();
                break;
            default:
                throw new ArgumentException($"Invalid loc {loc}");
        }

        if (_tileBounds != null)
            UpdateCoveredTurfs();

        if (HasEntity)
            PlaceEntity(target);
        else if (target is DreamObjectTurf or DreamObjectMob)
            CreateEntity();
    }

    private EntityUid CreateEntity() {
        _entity = AtomManager.CreateMovableEntity(this);
        SpriteComponent = EntityManager.GetComponent<DMISpriteComponent>(_entity);
        if (Appearance != null)
            AtomManager.SetSpriteAppearance((_entity, SpriteComponent), Appearance, dirty: true);
        if (!string.IsNullOrEmpty(_screenLoc))
            AtomManager.SetMovableScreenLoc(this, new ScreenLocation(_screenLoc));

        SetEntityMetaData();
        PlaceEntity(Loc is DreamObjectArea area ? FindAreaTurf(area) : Loc);
        OnEntityCreated();
        return _entity;
    }

    /// <summary>Lets a subtype attach its own components once the entity exists</summary>
    protected virtual void OnEntityCreated() { }

    private void SetEntityMetaData() {
        if (!EntityManager.TryGetComponent(_entity, out MetaDataComponent? metaData))
            return;

        MetaDataSystem?.SetEntityName(_entity, GetDisplayName(), metaData);
        MetaDataSystem?.SetEntityDescription(_entity, GetRTEntityDesc(), metaData);
    }

    private void PlaceEntity(DreamObjectAtom? target) {
        if (TransformSystem == null)
            return;

        switch (target) {
            case DreamObjectTurf turf:
                TransformSystem.SetParent(_entity, DreamMapManager.GetZLevelEntity(turf.Z));
                TransformSystem.SetWorldPosition(_entity, new Vector2(turf.X, turf.Y));
                break;
            case DreamObjectMovable movable:
                TransformSystem.SetParent(_entity, movable.Entity);
                TransformSystem.SetLocalPosition(_entity, Vector2.Zero);
                break;
            default:
                TransformSystem.SetParent(_entity, MapManager.GetMapOrInvalid(MapId.Nullspace));
                break;
        }
    }

    private void SetBound(string varName, DreamValue value) {
        int iconSize = DreamManager.WorldInstance.IconSize;
        int pixels = value.TryGetValueAsFloat(out var number) ? (int)MathF.Floor(number) : 0;

        _tileBounds ??= new TileBounds(iconSize);
        switch (varName) {
            case "bound_x": _tileBounds.X = pixels; break;
            case "bound_y": _tileBounds.Y = pixels; break;
            case "bound_width": _tileBounds.Width = pixels; break;
            case "bound_height": _tileBounds.Height = pixels; break;
        }

        if (_tileBounds.IsSingleTile(iconSize) && _tileBounds.Covered == null)
            _tileBounds = null;
    }

    /// <summary>The turfs these bounds overlap when standing on <paramref name="origin"/>, bottom row first, clipped to the map</summary>
    private IEnumerable<DreamObjectTurf> GetCoveredTurfs(DreamObjectTurf origin) {
        if (_tileBounds == null) {
            yield return origin;
            yield break;
        }

        int iconSize = DreamManager.WorldInstance.IconSize;
        int width = Math.Max(_tileBounds.Width, 1);
        int height = Math.Max(_tileBounds.Height, 1);
        int left = origin.X + FloorDiv(_tileBounds.X, iconSize);
        int right = origin.X + FloorDiv(_tileBounds.X + width - 1, iconSize);
        int bottom = origin.Y + FloorDiv(_tileBounds.Y, iconSize);
        int top = origin.Y + FloorDiv(_tileBounds.Y + height - 1, iconSize);

        for (int y = bottom; y <= top; y++) {
            for (int x = left; x <= right; x++) {
                if (DreamMapManager.TryGetTurfAt((x, y), origin.Z, out var turf))
                    yield return turf;
            }
        }
    }

    private static int FloorDiv(int dividend, int divisor) => (int)MathF.Floor(dividend / (float)divisor);

    private void UpdateCoveredTurfs() {
        if (_tileBounds?.Covered is { } previous) {
            foreach (var turf in previous)
                turf.Cell.Overlapping?.Remove(this);

            _tileBounds.Covered = null;
        }

        if (_tileBounds?.IsSingleTile(DreamManager.WorldInstance.IconSize) == true)
            _tileBounds = null;
        if (_tileBounds == null || Loc is not DreamObjectTurf locTurf || TransformSystem == null)
            return;

        foreach (var turf in GetCoveredTurfs(locTurf)) {
            if (turf == locTurf)
                continue;

            (turf.Cell.Overlapping ??= new List<DreamObjectMovable>(1)).Add(this);
            (_tileBounds.Covered ??= new List<DreamObjectTurf>(1)).Add(turf);
        }
    }

    private sealed class TileBounds(int iconSize) {
        public int X, Y;
        public int Width = iconSize, Height = iconSize;
        public List<DreamObjectTurf>? Covered;

        public bool IsSingleTile(int iconSize) => X == 0 && Y == 0 && Width == iconSize && Height == iconSize;
    }

    private static readonly string[] BoundVarNames = ["bound_x", "bound_y", "bound_width", "bound_height"];

    private void AddChild(DreamObjectMovable child) => (_children ??= new List<DreamObjectMovable>(1)).Add(child);

    private void RemoveChild(DreamObjectMovable child) {
        if (_children == null || !_children.Remove(child))
            return;
        if (_children.Count == 0)
            _children = null;
    }

    private DreamObjectTurf? FindAreaTurf(DreamObjectArea area) {
        DreamObjectTurf? first = null;
        foreach (var turf in area.Turfs) {
            if (first == null || (turf.Z, turf.X, turf.Y).CompareTo((first.Z, first.X, first.Y)) < 0)
                first = turf;
        }

        return first;
    }

    private void SetScreenLoc(string? screenLoc) {
        _screenLoc = screenLoc;
        if (string.IsNullOrEmpty(screenLoc) && !HasEntity)
            return;

        AtomManager.SetMovableScreenLoc(this, !string.IsNullOrEmpty(screenLoc) ? new ScreenLocation(screenLoc) : new ScreenLocation(0, 0, 0, 0));
    }
}
