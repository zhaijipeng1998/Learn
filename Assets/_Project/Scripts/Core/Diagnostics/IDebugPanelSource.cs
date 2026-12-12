namespace Wuxia.Core.Diagnostics
{
    /// <summary>
    /// 调试面板的分区契约。各模块自带一个实现，面板只负责把它们列出来，
    /// 不反过来依赖任何玩法模块。
    /// @trace UI-001
    /// </summary>
    public interface IDebugPanelSource
    {
        /// <summary>分区标题，显示在面板分组头上。</summary>
        string DebugSectionTitle { get; }

        /// <summary>用 IMGUI 画出本分区控件，每帧调用。</summary>
        void DrawDebugSection();
    }
}
