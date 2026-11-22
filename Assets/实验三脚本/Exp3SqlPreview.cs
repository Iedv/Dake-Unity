using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Serialization;

public sealed class Exp3SqlPreview : MonoBehaviour
{
    [SerializeField] private InputField keyInput;
    [SerializeField] private Button idTemplate;
    [FormerlySerializedAs("loginTemplate")]
    [SerializeField] private Button patternTemplate;
    [FormerlySerializedAs("codeTemplate")]
    [SerializeField] private Button orderTemplate;
    [SerializeField] private Text sqlPreview;
    [SerializeField] private Text wherePreview;
    [SerializeField] private Text additionalCondition;
    [SerializeField] private RectTransform inlineValueTag;
    [SerializeField] private Text inlineValue;
    [SerializeField] private Text parameterLabel;
    [SerializeField] private Text parameterValue;
    [SerializeField] private Text parameterNote;

    private enum Example { Id, Pattern, Order }
    private Example currentExample;
    private ScrollRect inlineScroll;
    private ScrollRect parameterScroll;
    private const string CodeColor = "#80CCFE";
    private const string StringColor = "#FFCD82";
    private const string QuoteColor = "#85E0AE";
    private const string CommentColor = "#91A0B5";
    private const string ErrorColor = "#FF7777";
    private static readonly Color InactiveTemplate = new Color32(242, 247, 253, 255);
    private static readonly Color ActiveTemplate = new Color32(183, 214, 252, 255);

    private void Awake()
    {
        inlineValue.supportRichText = true;
        parameterValue.supportRichText = true;
        parameterNote.supportRichText = false;
        parameterNote.resizeTextForBestFit = true;
        parameterNote.resizeTextMinSize = 12;
        parameterNote.resizeTextMaxSize = parameterNote.fontSize;
        inlineScroll = CreatePreviewScroll(inlineValue);
        parameterScroll = CreatePreviewScroll(parameterValue);
        idTemplate.onClick.AddListener(ShowIdTemplate);
        patternTemplate.onClick.AddListener(ShowPatternTemplate);
        orderTemplate.onClick.AddListener(ShowOrderTemplate);
        patternTemplate.GetComponentInChildren<Text>().text = "模糊匹配";
        orderTemplate.GetComponentInChildren<Text>().text = "排序表达式";
        ShowIdTemplate();
    }

    private void OnEnable()
    {
        keyInput.onValueChanged.AddListener(UpdateParameter);
        UpdateParameter(keyInput.text);
    }

    private void OnDisable()
    {
        keyInput.onValueChanged.RemoveListener(UpdateParameter);
    }

    private void ShowIdTemplate()
    {
        ShowTemplate(idTemplate, Example.Id);
    }

    private void ShowPatternTemplate()
    {
        ShowTemplate(patternTemplate, Example.Pattern);
    }

    private void ShowOrderTemplate()
    {
        ShowTemplate(orderTemplate, Example.Order);
    }

    private void ShowTemplate(Button template, Example example)
    {
        idTemplate.targetGraphic.color = template == idTemplate ? ActiveTemplate : InactiveTemplate;
        patternTemplate.targetGraphic.color = template == patternTemplate ? ActiveTemplate : InactiveTemplate;
        orderTemplate.targetGraphic.color = template == orderTemplate ? ActiveTemplate : InactiveTemplate;
        currentExample = example;
        sqlPreview.text = "<color=#80CCFE>SELECT</color> user, grade\n<color=#80CCFE>FROM</color> grades";
        wherePreview.text = example == Example.Id ? "<color=#80CCFE>WHERE</color> id ="
            : example == Example.Pattern ? "<color=#80CCFE>WHERE</color> user <color=#80CCFE>LIKE</color>"
            : "<color=#80CCFE>ORDER BY</color>";
        additionalCondition.gameObject.SetActive(true);
        parameterLabel.text = example == Example.Order ? "表达式 · 此处不加引号"
            : example == Example.Pattern ? "匹配模式 · 输入两侧保留 %" : "输入值 · 单引号字符串";

        Vector2 inset = inlineValueTag.offsetMin;
        inset.x = wherePreview.rectTransform.offsetMin.x + Mathf.Ceil(wherePreview.preferredWidth) + 10f;
        inlineValueTag.offsetMin = inset;
        UpdateParameter(keyInput.text);
    }

    private void UpdateParameter(string input)
    {
        input ??= string.Empty;
        // Match against the actual fragment, including the template's two quotes and suffix.
        // This is a concatenation demonstration; do not escape SQL quotes in the input.
        string value = currentExample == Example.Order ? (input.Length == 0 ? "id" : input)
            : currentExample == Example.Pattern ? "'%" + input + "%'" : "'" + input + "'";
        string suffix = currentExample == Example.Order ? " LIMIT 5" : string.Empty;
        string fragment = value + suffix;
        string[] colors = AnalyzeFragment(fragment, value.Length, out string note);
        string rendered = RenderFragment(fragment, colors, 0, value.Length);
        inlineValue.text = rendered;
        parameterValue.text = RenderFragment(fragment, colors, 0, value.Length, true);
        inlineValue.color = Color.white;
        parameterValue.color = Color.white;
        string prefix = currentExample == Example.Id ? "WHERE id = "
            : currentExample == Example.Pattern ? "WHERE user LIKE " : "ORDER BY ";
        string error = Exp3SqlSandbox.Validate("SELECT user, grade FROM grades " + prefix + fragment);
        parameterNote.text = error != null ? "示例语法待补全：" + error
            : currentExample == Example.Order ? "排序示例有效：可填 grade DESC, id 或 LENGTH(user)；长文本可拖动。"
            : note;
        additionalCondition.text = currentExample == Example.Order
            ? RenderFragment(fragment, colors, value.Length + 1, suffix.Length - 1)
            : currentExample == Example.Pattern ? "<color=#91A0B5>% 匹配任意长度；_ 匹配单个字符</color>"
            : "<color=#91A0B5>绿色：成对引号 · 红色：待补全</color>";

        RefreshPreviewScroll(inlineScroll, inlineValue);
        RefreshPreviewScroll(parameterScroll, parameterValue);
    }

    private static string[] AnalyzeFragment(string fragment, int valueLength, out string note)
    {
        var colors = new string[fragment.Length];
        char quote = '\0';
        int openingQuote = -1;
        int blockStart = -1;
        bool lineComment = false;
        bool hasComment = false;
        bool hasStructure = false;
        for (int i = 0; i < fragment.Length; i++)
        {
            char c = fragment[i];
            char next = i + 1 < fragment.Length ? fragment[i + 1] : '\0';
            if (lineComment && (c == '\r' || c == '\n'))
                lineComment = false;
            if (lineComment || blockStart >= 0)
            {
                colors[i] = CommentColor;
                if (blockStart >= 0 && c == '*' && next == '/')
                {
                    colors[++i] = CommentColor;
                    blockStart = -1;
                }
            }
            else if (quote != '\0')
            {
                colors[i] = StringColor;
                if (c != quote)
                    continue;
                if (next == quote)
                {
                    // SQL doubles a quote to represent a literal quote inside a string.
                    colors[i] = colors[++i] = StringColor;
                    continue;
                }
                colors[openingQuote] = colors[i] = QuoteColor;
                quote = '\0';
            }
            else if ((c == '-' && next == '-') || (c == '/' && next == '*'))
            {
                hasComment = true;
                lineComment = c == '-';
                if (!lineComment)
                    blockStart = i;
                colors[i] = colors[++i] = CommentColor;
            }
            else if (c == '\'' || c == '"')
            {
                quote = c;
                openingQuote = i;
                colors[i] = StringColor;
            }
            else
            {
                colors[i] = CodeColor;
                hasStructure |= i < valueLength && !char.IsWhiteSpace(c);
            }
        }

        if (quote != '\0')
        {
            colors[openingQuote] = ErrorColor;
            note = quote == '\''
                ? "红色单引号未闭合，请在输入末尾补一个 '，与模板引号配对。"
                : "红色双引号未闭合，请先补一个双引号，再检查末尾单引号。";
        }
        else if (blockStart >= 0)
        {
            colors[blockStart] = colors[blockStart + 1] = ErrorColor;
            note = "块注释未结束，请补全 */，再检查模板末尾单引号。";
        }
        else if (hasComment)
            note = "灰色部分是注释；其中的引号不参与匹配，后续条件可能被注释。";
        else if (hasStructure)
            note = "引号已配对；蓝色部分位于字符串外。引号配对不代表 SQL 语法正确。";
        else
            note = "引号已配对，输入位于字符串内；字符串内的单引号可写成两个单引号。";
        return colors;
    }

    private static string RenderFragment(string text, string[] colors, int start, int length,
        bool lightBackground = false)
    {
        var rendered = new StringBuilder();
        var elements = StringInfo.GetTextElementEnumerator(text.Substring(start, length));
        while (elements.MoveNext())
        {
            // Wrap each text element so user-supplied <color>, <size>, etc. cannot become UI markup.
            string element = elements.GetTextElement();
            if (element == "\r" || element == "\n" || element == "\r\n" || element == "\t")
                element = " ";
            string color = colors[start + elements.ElementIndex];
            if (lightBackground)
                color = color == StringColor ? "#8B4C0B"
                    : color == QuoteColor ? "#18794E"
                    : color == CodeColor ? "#175F9C"
                    : color == CommentColor ? "#66758A" : "#B42318";
            rendered.Append("<color=").Append(color).Append('>')
                .Append(element).Append("</color>");
        }
        return rendered.ToString();
    }

    private static ScrollRect CreatePreviewScroll(Text text)
    {
        // Keep every quote visible by allowing horizontal dragging instead of truncating SQL.
        RectTransform content = text.rectTransform;
        var viewportObject = new GameObject(text.name + "Viewport", typeof(RectTransform),
            typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
        viewportObject.layer = text.gameObject.layer;
        var viewport = (RectTransform)viewportObject.transform;
        viewport.SetParent(content.parent, false);
        viewport.SetSiblingIndex(content.GetSiblingIndex());
        viewport.anchorMin = content.anchorMin;
        viewport.anchorMax = content.anchorMax;
        viewport.pivot = content.pivot;
        viewport.sizeDelta = content.sizeDelta;
        viewport.anchoredPosition = content.anchoredPosition;
        viewportObject.GetComponent<Image>().color = Color.clear;
        content.SetParent(viewport, false);
        content.anchorMin = new Vector2(0f, 0f);
        content.anchorMax = new Vector2(0f, 1f);
        content.pivot = new Vector2(0f, 0.5f);
        content.sizeDelta = Vector2.zero;
        content.anchoredPosition = Vector2.zero;
        text.resizeTextForBestFit = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        var scroll = viewportObject.GetComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = true;
        scroll.vertical = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 24f;
        return scroll;
    }

    private static void RefreshPreviewScroll(ScrollRect scroll, Text text)
    {
        text.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
            Mathf.Ceil(text.preferredWidth) + 2f);
        scroll.StopMovement();
        scroll.horizontalNormalizedPosition = 0f;
    }
}
