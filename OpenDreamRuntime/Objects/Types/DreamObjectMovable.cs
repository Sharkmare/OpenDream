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
            case "bound_width":
            case "bound_height":
                value = new(DreamManager.WorldInstance.IconSize); // TODO: Custom bounds support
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
                // TODO: Unimplemented; just returns a list containing src.loc
                DreamList locs = ObjectTree.CreateList();
                locs.Add(new(Loc));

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
