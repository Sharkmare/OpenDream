using OpenDreamRuntime.Procs;
using OpenDreamRuntime.Rendering;
using OpenDreamShared.Dream;
using Robust.Shared.Map;

namespace OpenDreamRuntime.Objects.Types;

public sealed class DreamObjectImage : DreamObject {
    /// <summary>The image's entity, created on first use; a /mutable_appearance never has one</summary>
    public EntityUid Entity => HasEntity || IsMutableAppearance ? _entity : CreateEntity();
    public bool HasEntity => _entity.IsValid();
    public DMISpriteComponent? SpriteComponent { get; private set; }
    public ImmutableAppearance Appearance { get; private set; }
    public readonly bool IsMutableAppearance;
    private EntityUid _entity = EntityUid.Invalid;
    private DreamObject? _loc;
    private DreamList? _overlays;
    private DreamList? _underlays;
    private DreamList? _visContents;
    private DreamList? _filters;

    // /mutable_appearance.overlays and /mutable_appearance.underlays are normal lists
    private DreamList Overlays => _overlays ??= IsMutableAppearance ? ObjectTree.CreateList() : new DreamOverlaysList(ObjectTree.List.ObjectDefinition, this, AppearanceSystem, false);
    private DreamList Underlays => _underlays ??= IsMutableAppearance ? ObjectTree.CreateList() : new DreamOverlaysList(ObjectTree.List.ObjectDefinition, this, AppearanceSystem, true);
    private DreamList VisContents => _visContents ??= IsMutableAppearance ? ObjectTree.CreateList() : new DreamVisContentsList(ObjectTree.List.ObjectDefinition, PvsOverrideSystem, this);
    private DreamList Filters => _filters ??= IsMutableAppearance ? ObjectTree.CreateList() : new DreamFilterList(ObjectTree.List.ObjectDefinition, this);

    /// <summary>
    /// All the args in /image/New() after "icon" and "loc", in their correct order
    /// </summary>
    private static readonly string[] IconCreationArgs = {
        "icon_state",
        "layer",
        "dir",
        "pixel_x",
        "pixel_y"
    };

    public DreamObjectImage(DreamObjectDefinition objectDefinition) : base(objectDefinition) {
        IsMutableAppearance = objectDefinition.IsSubtypeOf(ObjectTree.MutableAppearance);
        Appearance = AtomManager.GetImmutableAppearanceFromDefinition(ObjectDefinition)
                     ?? new ImmutableAppearance(AtomManager.GetAppearanceFromDefinition(ObjectDefinition), null);
    }

    public void SetAppearance(ImmutableAppearance appearance, bool dirty = true) {
        Appearance = appearance;
        if (HasEntity)
            AtomManager.SetSpriteAppearance(new(_entity, SpriteComponent!), appearance, dirty);
    }

    private EntityUid CreateEntity() {
        //spawning an entity in nullspace means it never actually gets sent to any clients until it's placed on the map, or it gets a PVS override
        _entity = EntityManager.SpawnEntity(null, new MapCoordinates(0, 0, MapId.Nullspace));
        SpriteComponent = EntityManager.AddComponent<DMISpriteComponent>(_entity);
        AtomManager.SetSpriteAppearance(new(_entity, SpriteComponent), Appearance, dirty: true);
        return _entity;
    }

    public override void Initialize(DreamProcArguments args) {
        base.Initialize(args);

        DreamValue icon = args.GetArgument(0);
        if (icon.IsNull || !AtomManager.TryCreateAppearanceFrom(icon, out var mutableAppearance)) {
            // Use a default appearance, but log a warning about it if icon wasn't null
            mutableAppearance = Appearance.ToMutable(); //object def appearance is created in the constructor
            if (!icon.IsNull)
                Logger.GetSawmill("opendream.image")
                    .Warning($"Attempted to create an /image from {icon}. This is invalid and a default image was created instead.");
        }

        int argIndex = 1;
        DreamValue loc = args.GetArgument(1);
        if (loc.TryGetValueAsDreamObject(out _loc)) { // If it's not a DreamObject, it's actually icon_state and not loc
            argIndex = 2;
        }

        foreach (string argName in IconCreationArgs) {
            var arg = args.GetArgument(argIndex++);
            if (arg.IsNull)
                continue;

            AtomManager.SetAppearanceVar(mutableAppearance, argName, arg);
            if (argName == "dir" && arg.TryGetValueAsInteger(out var argDir) && argDir > 0) {
                // If a dir is explicitly given in the constructor then overlays using this won't use their owner's dir
                // Setting dir after construction does not affect this
                // This is undocumented and I hate it
                mutableAppearance.InheritsDirection = false;
            }
        }

        AtomManager.SetAtomAppearance(this, mutableAppearance);
        mutableAppearance.Dispose();
    }

    protected override bool TryGetVar(string varName, out DreamValue value) {
        // TODO: filters, transform
        switch(varName) {
            case "loc": {
                _loc?.IncRef();
                value = new(_loc);
                return true;
            }
            case "overlays":
                Overlays.IncRef();
                value = new(Overlays);
                return true;
            case "underlays":
                Underlays.IncRef();
                value = new(Underlays);
                return true;
            case "vis_contents":
                VisContents.IncRef();
                value = new(VisContents);
                return true;
            case "filters":
                Filters.IncRef();
                value = new(Filters);
                return true;
            default: {
                if (AtomManager.IsValidAppearanceVar(varName)) {
                    value = AtomManager.GetAppearanceVar(Appearance, varName);

                    return true;
                } else {
                    return base.TryGetVar(varName, out value);
                }
            }
        }
    }

    protected override void SetVar(string varName, DreamValue value) {
        switch (varName) {
            case "appearance": // Appearance var is mutable, don't use AtomManager.SetAppearanceVar()
                if (!AtomManager.TryCreateAppearanceFrom(value, out var newAppearance))
                    return; // Ignore attempts to set an invalid appearance

                // The dir does not get changed
                var originalAppearance = AtomManager.MustGetAppearance(this);
                newAppearance.Direction = originalAppearance.Direction;
                AtomManager.SetAtomAppearance(this, newAppearance);
                newAppearance.Dispose();
                break;
            case "loc":
                _loc?.DecRef();
                value.TryGetValueAsDreamObject(out _loc);
                break;
            case "overlays": {
                value.TryGetValueAsDreamList(out var valueList);

                // /mutable_appearance has some special behavior for its overlays and underlays vars
                // They're normal lists, not the special DreamOverlaysList.
                // Setting them to a list will create a copy of that list.
                // Otherwise it attempts to create an appearance and creates a new (normal) list with that appearance
                if (ObjectDefinition.IsSubtypeOf(ObjectTree.MutableAppearance)) {
                    if (valueList != null) {
                        _overlays?.DecRef();
                        _overlays = (DreamList)valueList.CreateCopy();
                    } else {
                        var overlay = DreamOverlaysList.CreateOverlayAppearance(AtomManager, value, AtomManager.MustGetAppearance(this).Icon);
                        if (overlay == null)
                            return;

                        Overlays.Cut();
                        Overlays.Add(new(overlay));
                        overlay.Dispose();
                    }

                    return;
                }

                Overlays.Cut();

                if (valueList != null) {
                    // TODO: This should postpone UpdateAppearance until after everything is added
                    foreach (DreamValue overlayValue in valueList.Enumerate()) {
                        Overlays.Add(overlayValue);
                    }
                } else if (!value.IsNull) {
                    Overlays.Add(value);
                }

                break;
            }
            case "underlays": {
                value.TryGetValueAsDreamList(out var valueList);

                // See the comment in the overlays setter for info on this
                if (ObjectDefinition.IsSubtypeOf(ObjectTree.MutableAppearance)) {
                    if (valueList != null) {
                        _underlays?.DecRef();
                        _underlays = (DreamList)valueList.CreateCopy();
                    } else {
                        var underlay = DreamOverlaysList.CreateOverlayAppearance(AtomManager, value, AtomManager.MustGetAppearance(this).Icon);
                        if (underlay == null)
                            return;

                        Underlays.Cut();
                        Underlays.Add(new(underlay));
                        underlay.Dispose();
                    }

                    return;
                }

                Underlays.Cut();

                if (valueList != null) {
                    // TODO: This should postpone UpdateAppearance until after everything is added
                    foreach (DreamValue underlayValue in valueList.Enumerate()) {
                        Underlays.Add(underlayValue);
                    }
                } else if (!value.IsNull) {
                    Underlays.Add(value);
                }

                break;
            }
            case "vis_contents": {
                value.TryGetValueAsDreamList(out var valueList);

                VisContents.Cut();

                if (valueList != null) {
                    // TODO: This should postpone UpdateAppearance until after everything is added
                    foreach (DreamValue visContentValue in valueList.Enumerate()) {
                        VisContents.Add(visContentValue);
                    }
                } else if (!value.IsNull) {
                    VisContents.Add(value);
                }

                break;
            }
            case "filters": {
                value.TryGetValueAsDreamList(out var valueList);

                Filters.Cut();

                // filters = list("type"=...) or list(filter(...), filter(...))
                if (valueList != null) { // filters = list("type"=...)
                    using var typeArg = valueList.GetElement(new("type"));

                    if (typeArg != DreamValue.Null) { // It's a single filter
                        var filterObject = DreamObjectFilter.TryCreateFilter(ObjectTree, valueList);
                        if (filterObject == null) // list() with invalid "type" is ignored
                            break;

                        Filters.Add(new(filterObject));
                        filterObject.DecRef();
                    } else { // It's a list of filters
                        foreach (var filter in valueList.Enumerate()) {
                            if (!filter.TryGetValueAsDreamObject<DreamObjectFilter>(out var filterObject)) {
                                if (!filter.TryGetValueAsDreamList(out var filterValues))
                                    continue;

                                filterObject = DreamObjectFilter.TryCreateFilter(ObjectTree, filterValues);
                                if (filterObject == null)
                                    continue;
                            }

                            Filters.Add(new(filterObject));
                            filterObject.DecRef();
                        }
                    }
                } else if (!value.IsNull) {
                    Filters.Add(value);
                }

                break;
            }
            case "override": {
                using var mutableAppearance = Appearance.ToMutable();
                mutableAppearance.Override = value.IsTruthy();
                AtomManager.SetAtomAppearance(this, mutableAppearance);
                break;
            }
            default:
                if (AtomManager.IsValidAppearanceVar(varName)) {
                    using var mutableAppearance = Appearance.ToMutable();
                    AtomManager.SetAppearanceVar(mutableAppearance, varName, value);
                    AtomManager.SetAtomAppearance(this, mutableAppearance);
                    break;
                }

                base.SetVar(varName, value);
                break;
        }
    }

    public DreamObject? GetAttachedLoc() {
        return _loc;
    }

    protected override void HandleDeletion() {
        if (HasEntity) {
            EntityManager.DeleteEntity(_entity);
        }

        _overlays?.DecRef();
        _underlays?.DecRef();
        _visContents?.DecRef();
        _filters?.DecRef();
        base.HandleDeletion();
    }
}
