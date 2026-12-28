using System;

namespace SliceVR.UI
{
    /// <summary>
    /// Mô tả một thử thách thao tác khám phá mặt cong trong SliceVR (không chấm điểm).
    /// </summary>
    public sealed class DiscoveryChallenge
    {
        public string Id { get; }
        public string Title { get; }
        public string Prompt { get; }
        public string Insight { get; }
        public Func<ControlPanelState, bool> IsSatisfied { get; }

        public DiscoveryChallenge(
            string id,
            string title,
            string prompt,
            string insight,
            Func<ControlPanelState, bool> isSatisfied)
        {
            Id = id ?? string.Empty;
            Title = title ?? string.Empty;
            Prompt = prompt ?? string.Empty;
            Insight = insight ?? string.Empty;
            IsSatisfied = isSatisfied ?? (_ => false);
        }
    }
}
