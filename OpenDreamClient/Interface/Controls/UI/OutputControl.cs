using System.Numerics;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Utility;

namespace OpenDreamClient.Interface.Controls.UI;

/// <summary>
/// Similar functionality to RobustToolbox's OutputPanel
/// Works with inline controls in the rich texts
/// </summary>
public sealed class OutputControl : Control {
    public StyleBox? StyleBoxOverride {
        get => _panelContainer.PanelOverride;
        set => _panelContainer.PanelOverride = value;
    }

    public float ScrollOffset {
        get => _scrollContainer.VScrollTarget;
        set => _scrollContainer.VScroll = value;
    }

    public bool IsShowingNewestLine => _scrollContainer.IsShowingNewestLine;

    private readonly PanelContainer _panelContainer;
    private readonly NewestLineScrollContainer _scrollContainer;
    private readonly BoxContainer _messageContainer;

    public OutputControl() {
        _messageContainer = new BoxContainer {
            Orientation = BoxContainer.LayoutOrientation.Vertical
        };

        _scrollContainer = new NewestLineScrollContainer(_messageContainer) {
            HorizontalExpand = true,
            VerticalExpand = true,
            HScrollEnabled = false
        };

        _panelContainer = new PanelContainer {
            HorizontalExpand = true,
            VerticalExpand = true,
            Children = { _scrollContainer }
        };

        AddChild(_panelContainer);
    }

    public void AddMessage(FormattedMessage message) {
        var label = new RichTextLabel();

        label.SetMessage(message);
        _messageContainer.AddChild(label);
    }

    // Adding a line re-arranges only the scroll container, so it is the one that has to follow the newest line
    private sealed class NewestLineScrollContainer : ScrollContainer {
        private const float NewestLineTolerance = 1f;

        private readonly Control _content;

        public NewestLineScrollContainer(Control content) {
            _content = content;
            AddChild(content);
        }

        public bool IsShowingNewestLine => VScrollTarget + Height >= _content.Height - NewestLineTolerance;

        protected override Vector2 ArrangeOverride(Vector2 finalSize) {
            // Dream Seeker keeps the newest line in view while the output is scrolled to its end
            var followNewest = IsShowingNewestLine;
            var arrangedSize = base.ArrangeOverride(finalSize);
            if (followNewest)
                VScroll = float.MaxValue;

            return arrangedSize;
        }
    }
}
