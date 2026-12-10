namespace DiabloEdit.App
{
    /// <summary>
    /// 人物编辑视图统一接口（对应原 CCharacterDialogBase 的 UpdateUI/GatherData/ResetAll/LoadText）。
    /// </summary>
    public interface ICharacterView
    {
        /// <summary>从 AppState.Character 读取并刷新界面。</summary>
        void UpdateUI();

        /// <summary>把界面数据写回 AppState.Character；返回 false 表示校验失败。</summary>
        bool GatherData();

        /// <summary>清空全部界面数据。</summary>
        void ResetAll();

        /// <summary>按当前语言重新载入全部界面文字。</summary>
        void LoadText();
    }
}
