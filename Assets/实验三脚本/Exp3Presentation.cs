using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(SQLInjectionSimulator))]
public sealed class Exp3Presentation : MonoBehaviour
{
    [SerializeField] private RectTransform resultViewport;
    [SerializeField] private Text evidenceSummary;

    private static readonly Color Ink = new Color32(27, 49, 75, 255);
    private static readonly Color RowBackground = new Color32(229, 237, 248, 255);
    private static readonly Color SelectedBackground = new Color32(191, 218, 249, 255);

    private readonly List<ResultRow> rows = new List<ResultRow>();
    private SQLInjectionSimulator simulator;
    private ScrollRect resultScroll;
    private RectTransform resultContent;
    private Text achievementStatus;
    private (string Employee, string Rating)? evidence;

    private void Awake()
    {
        simulator = GetComponent<SQLInjectionSimulator>();
        CreateResultList();
        CreateSandboxControls();
        simulator.QueryCompleted += ShowResults;
        simulator.DataReset += ClearEvidence;
        RefreshEvidence();
    }

    private void OnDestroy()
    {
        simulator.QueryCompleted -= ShowResults;
        simulator.DataReset -= ClearEvidence;
    }

    private void CreateResultList()
    {
        resultViewport.gameObject.AddComponent<RectMask2D>();
        resultContent = (RectTransform)new GameObject("记录列表", typeof(RectTransform)).transform;
        resultContent.gameObject.layer = resultViewport.gameObject.layer;
        resultContent.SetParent(resultViewport, false);
        resultContent.anchorMin = new Vector2(0f, 1f);
        resultContent.anchorMax = Vector2.one;
        resultContent.pivot = new Vector2(0.5f, 1f);
        resultContent.anchoredPosition = Vector2.zero;
        resultContent.sizeDelta = Vector2.zero;

        var layout = resultContent.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 6f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;
        var fitter = resultContent.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        resultScroll = resultViewport.gameObject.AddComponent<ScrollRect>();
        resultScroll.content = resultContent;
        resultScroll.viewport = resultViewport;
        resultScroll.horizontal = false;
        resultScroll.movementType = ScrollRect.MovementType.Clamped;
        resultScroll.scrollSensitivity = 36f;
    }

    private void ShowResults(IReadOnlyList<(string Employee, string Rating)> records, string message)
    {
        simulator.resultText.text = message;
        achievementStatus.text = simulator.AchievementCount == 0
            ? string.Empty : $"隐藏成就 {simulator.AchievementCount}/3 · 本次运行内保留";
        evidence = null;

        for (int i = rows.Count; i < records.Count; i++)
        {
            rows.Add(CreateRow());
        }

        for (int i = 0; i < rows.Count; i++)
        {
            ResultRow row = rows[i];
            row.Button.gameObject.SetActive(i < records.Count);
            if (i < records.Count)
            {
                row.Record = records[i];
                row.Employee.text = row.Record.Employee;
                row.Rating.text = row.Record.Rating;
            }
        }

        RefreshEvidence();
        LayoutRebuilder.ForceRebuildLayoutImmediate(resultContent);
        resultScroll.StopMovement();
        resultScroll.verticalNormalizedPosition = 1f;
    }

    private ResultRow CreateRow()
    {
        var rowObject = new GameObject("查询记录", typeof(RectTransform), typeof(Image),
            typeof(Button), typeof(LayoutElement));
        rowObject.layer = resultContent.gameObject.layer;
        rowObject.transform.SetParent(resultContent, false);
        rowObject.GetComponent<LayoutElement>().preferredHeight = 48f;
        var row = new ResultRow
        {
            Button = rowObject.GetComponent<Button>(),
            Employee = CreateCell(rowObject.transform, "员工", 0f, 0.50f, TextAnchor.MiddleLeft),
            Rating = CreateCell(rowObject.transform, "评级", 0.50f, 0.70f, TextAnchor.MiddleCenter),
            Marker = CreateCell(rowObject.transform, "标记状态", 0.70f, 1f, TextAnchor.MiddleRight)
        };
        row.Button.targetGraphic = rowObject.GetComponent<Image>();
        row.Button.onClick.AddListener(() => SelectEvidence(row.Record));
        return row;
    }

    private Text CreateCell(Transform parent, string name, float start, float end, TextAnchor alignment)
    {
        var cell = new GameObject(name, typeof(RectTransform), typeof(Text));
        cell.layer = parent.gameObject.layer;
        var rect = (RectTransform)cell.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(start, 0f);
        rect.anchorMax = new Vector2(end, 1f);
        rect.offsetMin = new Vector2(18f, 0f);
        rect.offsetMax = new Vector2(-18f, 0f);

        var text = cell.GetComponent<Text>();
        text.font = simulator.resultText.font;
        text.fontSize = 28;
        text.alignment = alignment;
        text.color = Ink;
        text.raycastTarget = false;
        text.supportRichText = false;
        return text;
    }

    private void ClearEvidence()
    {
        evidence = null;
        RefreshEvidence();
    }

    private void CreateSandboxControls()
    {
        // Reuse the space above the list; no new inspector references are required.
        Transform parent = resultViewport.parent;
        var buttonObject = new GameObject("重置实验数据", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.layer = resultViewport.gameObject.layer;
        var rect = (RectTransform)buttonObject.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.57f, 1f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = new Vector2(-24f, -234f);
        rect.sizeDelta = new Vector2(150f, 38f);
        buttonObject.GetComponent<Image>().color = SelectedBackground;
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = buttonObject.GetComponent<Image>();
        button.onClick.AddListener(simulator.ResetData);
        Text label = CreateCell(rect, "重置文字", 0f, 1f, TextAnchor.MiddleCenter);
        label.fontSize = 22;
        label.rectTransform.offsetMin = Vector2.zero;
        label.rectTransform.offsetMax = Vector2.zero;
        label.text = "重置数据";

        achievementStatus = CreateCell(parent, "隐藏成就状态", 0f, 0.57f, TextAnchor.MiddleLeft);
        RectTransform statusRect = achievementStatus.rectTransform;
        statusRect.anchorMin = new Vector2(0f, 1f);
        statusRect.anchorMax = new Vector2(0.57f, 1f);
        statusRect.offsetMin = new Vector2(220f, -248f);
        statusRect.offsetMax = new Vector2(-190f, -220f);
        achievementStatus.fontSize = 20;
        achievementStatus.resizeTextForBestFit = true;
        achievementStatus.resizeTextMinSize = 12;
        achievementStatus.resizeTextMaxSize = 20;
        achievementStatus.color = new Color32(139, 76, 11, 255);
        achievementStatus.text = string.Empty;
        evidenceSummary.supportRichText = false;
        simulator.resultText.resizeTextForBestFit = true;
        simulator.resultText.resizeTextMinSize = 16;
        simulator.resultText.resizeTextMaxSize = simulator.resultText.fontSize;
    }

    private void SelectEvidence((string Employee, string Rating) record)
    {
        evidence = IsEvidence(record) ? null : record;
        RefreshEvidence();
    }

    private bool IsEvidence((string Employee, string Rating) record)
    {
        return evidence.HasValue && evidence.Value.Equals(record);
    }

    private void RefreshEvidence()
    {
        evidenceSummary.text = evidence.HasValue
            ? $"已标记线索  ·  {evidence.Value.Employee}，评级 {evidence.Value.Rating}"
            : "本轮线索  ·  尚未标记。可返回实验操作，标记一条查询记录。";

        foreach (ResultRow row in rows)
        {
            bool selected = IsEvidence(row.Record);
            row.Button.targetGraphic.color = selected ? SelectedBackground : RowBackground;
            row.Marker.text = selected ? "已标记" : "标记为线索";
        }
    }

    private sealed class ResultRow
    {
        public Button Button;
        public Text Employee;
        public Text Rating;
        public Text Marker;
        public (string Employee, string Rating) Record;
    }
}
