using System.Collections.Generic;
using TheShadowWood.Core.UI;

namespace TheShadowWood.Environment.Tests
{
    public sealed class FakeSubtitleService : ISubtitleService
    {
        public List<string> Lines { get; } = new List<string>();
        public bool IsShowing => Lines.Count > 0;

        public void Show(string text, float duration)
        {
            Lines.Add(text);
        }

        public void Hide()
        {
            Lines.Clear();
        }
    }
}
