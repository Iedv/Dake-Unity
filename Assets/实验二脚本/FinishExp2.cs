using UnityEngine;
using UnityEngine.UI;

public class FinishExp2 : MonoBehaviour
{
    public InputField answerInputField;
    public Button submitButton;
    public GameObject feedbackPanel;
    public Text feedbackText;

    private void Start()
    {
        submitButton.onClick.AddListener(OnSubmitButtonClicked);
        feedbackText.supportRichText = false;
        feedbackText.resizeTextForBestFit = true;
        feedbackText.resizeTextMinSize = 24;
        feedbackText.resizeTextMaxSize = 35;
        ((RectTransform)feedbackPanel.transform).sizeDelta = new Vector2(900, 400);
        var textRect = feedbackText.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(36, 90);
        textRect.offsetMax = new Vector2(-36, -36);
        feedbackPanel.SetActive(false);
    }

    private void OnSubmitButtonClicked()
    {
        Exp2Session.EnsureUser(GlobalState.CurrentUsername);
        string blocked = Exp2Session.SubmissionBlockReason();
        if (blocked != null) { ShowFeedback(blocked); return; }
        string answer = answerInputField.text.Trim();
        if (answer.Length == 0) { ShowFeedback("请输入攻击机的 IP 地址。"); return; }

        bool correct = answer == GlobalState.answerOfLab2;
        submitButton.interactable = false;
        ShowFeedback(correct ? "答案正确，正在保存完成记录…" : "回答错误，正在保存本次作答记录…");
        StartCoroutine(Exp2Api.Post(correct ? "record-experiment-time" : "addErrorCount",
            correct ? "endTime" : null, null, response =>
        {
            if (response.Succeeded)
            {
                if (correct) Exp2Session.ConfirmCompletion();
                ShowFeedback(correct ? "回答正确！实验已完成，记录已保存。" : "回答错误，再想想吧。本次作答记录已保存。");
            }
            else
                ShowFeedback((correct ? "答案正确，但完成记录未确认保存。" : "答案错误，本次作答记录未确认保存。")
                    + "\n" + response.message);
            submitButton.interactable = !Exp2Session.Completed;
        }));
    }

    private void ShowFeedback(string message)
    {
        feedbackText.text = message;
        feedbackPanel.SetActive(true);
    }
}
