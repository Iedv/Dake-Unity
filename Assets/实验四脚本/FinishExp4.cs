using System;
using UnityEngine;
using UnityEngine.UI;

public class FinishExp4 : MonoBehaviour
{
    public InputField answerInputField; // 文本输入框，用于提交答案
    public Button submitButton;         // 提交按钮
    public GameObject feedbackPanel;    // 提交反馈Panel
    public Text feedbackText;           // 反馈Panel上的文本框

    private void Start()
    {
        // 绑定提交按钮的点击事件
        submitButton.onClick.AddListener(OnSubmitButtonClicked);

        // 避免答案反馈被当作富文本解析
        feedbackText.supportRichText = false;

        // 初始化时隐藏反馈Panel
        feedbackPanel.SetActive(false);
    }

    private void OnSubmitButtonClicked()
    {
        Exp4Session.EnsureUser(GlobalState.CurrentUsername);

        // 未开始、未检测成功、已完成或正在保存时不允许提交
        string blocked = Exp4Session.SubmissionBlockReason();
        if (blocked != null)
        {
            ShowFeedback(blocked);
            return;
        }

        // 获取用户输入的答案
        string userAnswer = answerInputField.text.Trim();
        if (userAnswer.Length == 0)
        {
            ShowFeedback("请输入攻击源 IP。");
            return;
        }

        bool correct = string.Equals(userAnswer, GlobalState.answerOfLab4, StringComparison.Ordinal);
        submitButton.interactable = false;
        ShowFeedback(correct ? "答案正确，正在保存完成记录…" : "回答错误，正在保存本次作答记录…");

        StartCoroutine(Exp4Api.Post(correct ? "record-experiment-time" : "addErrorCount",
            correct ? "endTime" : null, null, response =>
        {
            if (response.Succeeded)
            {
                if (correct) Exp4Session.ConfirmCompletion();
                ShowFeedback(correct
                    ? "回答正确！实验已完成，记录已保存。"
                    : "回答错误，再想想吧。本次作答记录已保存。");
            }
            else
            {
                ShowFeedback((correct
                    ? "答案正确，但完成记录未确认保存。"
                    : "答案错误，本次作答记录未确认保存。") + "\n" + response.message);
            }
            submitButton.interactable = !Exp4Session.Completed;
        }));
    }

    private void ShowFeedback(string message)
    {
        feedbackText.text = message;
        feedbackPanel.SetActive(true);
    }
}
