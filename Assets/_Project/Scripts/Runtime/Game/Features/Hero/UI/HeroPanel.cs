using SLG.Framework.UI.Base;
using SLG.Framework.UI.Core;
using SLG.Game.Features.Hero.Data;

namespace SLG.Game.Features.Hero.UI
{
    using UnityEngine;
    using UnityEngine.UI;
    using SLG.Framework.UI.Lists;
    using System.Collections.Generic;
    /// <summary>
    /// 武将页面。
    /// 用于展示和管理玩家拥有的武将。
    /// </summary>
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "", sourceAssembly: "SLG.Runtime", sourceClassName: "HeroPanel")]
    public class HeroPanel : UIPanelBase
    {
        [Header("Buttons")]
        [SerializeField] private Button btnBack;
        [Header("Hero List")]
        [SerializeField] private ScrollRect heroScrollRect;
        [SerializeField] private HeroRow heroRowPrefab;
        private readonly List<HeroData> heroDataList = new();
        private VirtualRowList<HeroRow, int> rows;
        private System.Action<HeroData> click;

        protected override void OnCreate()
        {
            BindButtons();
            GenerateMockData();
            click = OnClickHeroItem;
            rows = new VirtualRowList<HeroRow, int>(heroScrollRect, heroRowPrefab,
                heroRowPrefab.Height, 24, 2, () => (heroDataList.Count + HeroRow.Capacity - 1) / HeroRow.Capacity,
                index => index, index => index, (row, index) => row.Bind(heroDataList, index, click),
                paddingTop: 12, paddingBottom: 12);
        }


        /// <summary>
        /// 生成假武将数据。
        /// </summary>
        private void GenerateMockData()
        {
            heroDataList.Clear();
            heroDataList.Add(new HeroData(1001, 30, 12500));
            heroDataList.Add(new HeroData(1002, 28, 11800));
            heroDataList.Add(new HeroData(1003, 25, 9600));
            heroDataList.Add(new HeroData(1004, 32, 13200));
            heroDataList.Add(new HeroData(1005, 22, 8900));

            heroDataList.Add(new HeroData(1001, 18, 7600));
            heroDataList.Add(new HeroData(1002, 20, 8200));
            heroDataList.Add(new HeroData(1003, 16, 6400));
            heroDataList.Add(new HeroData(1004, 26, 10400));
            heroDataList.Add(new HeroData(1005, 14, 5100));
        }

        protected override void OnEnter(object data) => rows.Activate();
        protected override void OnClosed() => rows.Deactivate();
        private void LateUpdate()
        {
            if (IsOpen) rows.Tick();
        }

        public void BindButtons()
        {
            if (btnBack != null)
            {
                btnBack.onClick.AddListener(OnClickBack);
            }
        }

        public void OnClickBack()

        {
            Debug.Log("OnClickBack");
            UIManager.Instance.Back();
        }

        private void OnClickHeroItem(HeroData data)
        {
            // Debug.Log($"点击武将：{data.heroId} - {data.heroName}");
            UIManager.Instance.OpenUI<HeroDetailPanel>(SLG.Game.Configuration.UI.UIKeys.HeroDetailPanel, data);
        }
        protected override void OnDispose()
        {
            rows?.Dispose();
            if (btnBack) btnBack.onClick.RemoveListener(OnClickBack);
        }
    }
}
