// Copy this file into an isolated Unity project's Assets/Editor folder with the four runtime scripts.
using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class Exp3SqlUnityIntegration
{
    private static int assertions;
    private static void Assert(bool value, string name)
    {
        assertions++;
        if (!value) throw new Exception(name);
    }
    private static void Set(object target, string field, object value)
    { target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value); }
    private static object Get(object target, string field)
    { return target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target); }
    private static void Call(object target, string method, params object[] values)
    { target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, values); }
    private static RectTransform Rect(string name, Transform parent)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(600f, 40f);
        return rect;
    }
    private static Text Text(string name, Transform parent)
    {
        var text = Rect(name, parent).gameObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 24;
        return text;
    }
    private static Button Button(string name, Transform parent)
    {
        var rect = Rect(name, parent);
        rect.gameObject.AddComponent<Image>();
        var button = rect.gameObject.AddComponent<Button>();
        Text(name + "Label", rect).text = name;
        return button;
    }
    public static void Run()
    {
        GameObject root = null;
        try
        {
            root = new GameObject("Exp3Integration", typeof(RectTransform), typeof(Canvas));
            root.SetActive(false);
            var input = Rect("Input", root.transform).gameObject.AddComponent<InputField>();
            input.textComponent = Text("InputText", input.transform);
            var queryButton = Button("Query", root.transform);
            var output = Text("Result", root.transform);
            var simulator = root.AddComponent<SQLInjectionSimulator>();
            simulator.inputField = input;
            simulator.queryButton = queryButton;
            simulator.resultText = output;
            var presentation = root.AddComponent<Exp3Presentation>();
            RectTransform list = Rect("List", root.transform);
            Text evidence = Text("Evidence", root.transform);
            Set(presentation, "resultViewport", list);
            Set(presentation, "evidenceSummary", evidence);

            var preview = root.AddComponent<Exp3SqlPreview>();
            Button id = Button("ID", root.transform);
            Button pattern = Button("Pattern", root.transform);
            Button order = Button("Order", root.transform);
            Text sql = Text("SQL", root.transform);
            Text where = Text("Where", root.transform);
            Text suffix = Text("Suffix", root.transform);
            RectTransform tag = Rect("InlineTag", root.transform);
            Text inline = Text("Inline", tag);
            Text parameter = Text("Parameter", root.transform);
            Text note = Text("Note", root.transform);
            Set(preview, "keyInput", input);
            Set(preview, "idTemplate", id);
            Set(preview, "patternTemplate", pattern);
            Set(preview, "orderTemplate", order);
            Set(preview, "sqlPreview", sql);
            Set(preview, "wherePreview", where);
            Set(preview, "additionalCondition", suffix);
            Set(preview, "inlineValueTag", tag);
            Set(preview, "inlineValue", inline);
            Set(preview, "parameterLabel", Text("ParameterLabel", root.transform));
            Set(preview, "parameterValue", parameter);
            Set(preview, "parameterNote", note);

            // Lifecycle is invoked explicitly in edit mode; no play-mode telemetry is started.
            Call(simulator, "Start");
            Call(presentation, "Awake");
            Call(preview, "Awake");
            Call(preview, "OnEnable");
            input.text = "10q174bw";
            queryButton.onClick.Invoke();
            Assert(output.text.Contains("1"), "query button uses interpreter");
            Assert(list.GetComponentsInChildren<Button>(true).Length == 1, "normal query creates a result row");
            input.text = "' OR 1=2 --";
            queryButton.onClick.Invoke();
            Assert(output.text.Contains("0"), "false predicate is empty");
            Assert(!list.GetComponentInChildren<Button>(true).gameObject.activeSelf, "stale rows hidden");

            pattern.onClick.Invoke();
            input.text = "甲";
            Assert(where.text.Contains("LIKE") && inline.text.Contains("%"), "pattern example adds wildcards");
            order.onClick.Invoke();
            input.text = "grade DESC, id";
            Assert(where.text.Contains("ORDER BY") && suffix.text.Contains("L"), "order example and LIMIT suffix");
            Assert(!inline.text.Contains("'"), "order position is unquoted");
            Assert(note.text.Contains("有效"), "order syntax validated");
            input.text = "grade DESC '";
            Assert(note.text.Contains("待补全") && inline.text.Contains("#FF7777"), "invalid quote is red and diagnosed");
            id.onClick.Invoke();
            input.text = "O''Reilly";
            Assert(inline.text.Contains("#85E0AE") && !inline.text.Contains("#FF7777"), "escaped quotes match");
            input.text = new string('x', 200);
            Assert(inline.text.Length > 200 && inline.GetComponentInParent<ScrollRect>(true) != null,
                "long values retain full content and can scroll");
            input.text = "<size=99>";
            Assert(!inline.text.Contains("<size=99>"), "input is not rich text markup");

            var sandbox = (Exp3SqlSandbox)Get(simulator, "sandbox");
            var changed = sandbox.ExecuteInput("'; UPDATE grades SET grade='S' WHERE id=1; --");
            Call(presentation, "ShowResults", changed.Rows, changed.Message);
            Assert(output.text.Contains("隐藏成就") && ((Text)Get(presentation, "achievementStatus")).text.Contains("1/3"),
                "achievement is shown, not overwritten by generic query feedback");
            list.GetComponentInChildren<Button>(true).onClick.Invoke();
            Assert(evidence.text.Contains("员工甲"), "updated result can be marked as evidence");
            Transform reset = root.transform.Find("重置实验数据");
            Assert(reset != null, "reset button exists without inspector wiring");
            reset.GetComponent<Button>().onClick.Invoke();
            Assert(input.text == "" && output.text.Contains("已恢复"), "reset button clears input and explains reset");
            Assert(sandbox.RowCount == 5 && sandbox.AchievementCount == 1, "reset restores rows and retains achievement");
            Assert(!evidence.text.Contains("员工甲"), "reset clears marked evidence");
            Assert(sandbox.ExecuteInput("10q174bw").Rows[0].Rating == "D", "reset restores original rating");
            Call(preview, "OnDisable");
            Debug.Log("EXP3 INTEGRATION PASS: " + assertions + " assertions");
            UnityEngine.Object.DestroyImmediate(root);
            root = null;
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            if (root != null) UnityEngine.Object.DestroyImmediate(root);
            EditorApplication.Exit(1);
        }
    }
}
