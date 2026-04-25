using UnityEngine;
using TurnBasedTactics.ScriptableObjects;
using System.Collections.Generic;
using System;

namespace TurnBasedTactics.Dialogue
{
    public class DialogueManager : MonoBehaviour
    {
        public static DialogueManager Instance;

        [Header("对话UI引用")]
        [SerializeField] private GameObject _dialoguePanel;
        [SerializeField] private UnityEngine.UI.Text _speakerNameText;
        [SerializeField] private UnityEngine.UI.Text _dialogueText;
        [SerializeField] private UnityEngine.UI.Image _speakerPortrait;
        [SerializeField] private Transform _choicesContainer;
        [SerializeField] private GameObject _choiceButtonPrefab;

        private DialogueDataSO _currentDialogue;
        private DialogueNode _currentNode;
        private bool _isDialogueActive = false;
        private bool _isWaitingForInput = false;

        public event Action OnDialogueStarted;
        public event Action OnDialogueEnded;
        public event Action<DialogueNode> OnNodeStarted;
        public event Action<int> OnChoiceSelected;

        public bool IsDialogueActive => _isDialogueActive;
        public DialogueDataSO CurrentDialogue => _currentDialogue;
        public DialogueNode CurrentNode => _currentNode;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }

            if (_dialoguePanel != null)
            {
                _dialoguePanel.SetActive(false);
            }
        }

        public void StartDialogue(DialogueDataSO dialogueData)
        {
            if (dialogueData == null)
            {
                Debug.LogWarning("Dialogue data is null!");
                return;
            }

            _currentDialogue = dialogueData;
            _isDialogueActive = true;

            // 显示对话面板
            if (_dialoguePanel != null)
            {
                _dialoguePanel.SetActive(true);
            }

            OnDialogueStarted?.Invoke();

            // 开始第一个节点
            StartNode(dialogueData.StartNodeIndex);
        }

        private void StartNode(int nodeIndex)
        {
            if (_currentDialogue == null || nodeIndex < 0 || nodeIndex >= _currentDialogue.DialogueNodes.Count)
            {
                EndDialogue();
                return;
            }

            _currentNode = _currentDialogue.DialogueNodes[nodeIndex];
            _isWaitingForInput = false;

            OnNodeStarted?.Invoke(_currentNode);

            // 显示节点内容
            DisplayNode(_currentNode);

            // 检查是否是结束节点
            if (_currentNode.IsEndNode)
            {
                EndDialogue();
                return;
            }

            // 应用节点触发效果
            ApplyTrigger(_currentNode);

            // 检查是否有选项
            if (_currentNode.Choices != null && _currentNode.Choices.Count > 0)
            {
                DisplayChoices(_currentNode.Choices);
            }
            else
            {
                // 自动前进
                _isWaitingForInput = true;
            }
        }

        private void DisplayNode(DialogueNode node)
        {
            if (_speakerNameText != null)
            {
                _speakerNameText.text = !string.IsNullOrEmpty(node.SpeakerName) 
                    ? node.SpeakerName 
                    : (node.Speaker != null ? node.Speaker.DisplayName : "");
            }

            if (_dialogueText != null)
            {
                _dialogueText.text = node.DialogueText;
            }

            if (_speakerPortrait != null)
            {
                if (node.SpeakerPortrait != null)
                {
                    _speakerPortrait.sprite = node.SpeakerPortrait;
                    _speakerPortrait.gameObject.SetActive(true);
                }
                else if (node.Speaker != null && node.Speaker.Portrait != null)
                {
                    _speakerPortrait.sprite = node.Speaker.Portrait;
                    _speakerPortrait.gameObject.SetActive(true);
                }
                else
                {
                    _speakerPortrait.gameObject.SetActive(false);
                }
            }
        }

        private void DisplayChoices(List<DialogueChoice> choices)
        {
            if (_choicesContainer == null || _choiceButtonPrefab == null)
            {
                return;
            }

            // 清除现有选项
            foreach (Transform child in _choicesContainer)
            {
                Destroy(child.gameObject);
            }

            // 创建新选项
            for (int i = 0; i < choices.Count; i++)
            {
                DialogueChoice choice = choices[i];

                // 检查选项条件
                if (!CheckChoiceCondition(choice))
                {
                    continue;
                }

                GameObject choiceObj = Instantiate(_choiceButtonPrefab, _choicesContainer);
                UnityEngine.UI.Button button = choiceObj.GetComponent<UnityEngine.UI.Button>();
                UnityEngine.UI.Text buttonText = choiceObj.GetComponentInChildren<UnityEngine.UI.Text>();

                if (buttonText != null)
                {
                    buttonText.text = choice.ChoiceText;
                }

                if (button != null)
                {
                    int choiceIndex = i;
                    button.onClick.AddListener(() => SelectChoice(choiceIndex));
                }
            }

            _choicesContainer.gameObject.SetActive(true);
        }

        private bool CheckChoiceCondition(DialogueChoice choice)
        {
            switch (choice.Condition)
            {
                case DialogueChoiceCondition.None:
                    return true;
                case DialogueChoiceCondition.HasItem:
                    // TODO: 检查是否有物品
                    return true;
                case DialogueChoiceCondition.HasCompletedQuest:
                    // TODO: 检查是否完成任务
                    return true;
                case DialogueChoiceCondition.CharacterLevel:
                    // TODO: 检查角色等级
                    return true;
                case DialogueChoiceCondition.CharacterAffinity:
                    // TODO: 检查角色好感度
                    return true;
                default:
                    return true;
            }
        }

        public void SelectChoice(int choiceIndex)
        {
            if (_currentNode == null || choiceIndex < 0 || choiceIndex >= _currentNode.Choices.Count)
            {
                return;
            }

            DialogueChoice choice = _currentNode.Choices[choiceIndex];
            OnChoiceSelected?.Invoke(choiceIndex);

            // 隐藏选项
            if (_choicesContainer != null)
            {
                _choicesContainer.gameObject.SetActive(false);
            }

            // 跳转到下一个节点
            StartNode(choice.NextNodeId);
        }

        public void AdvanceDialogue()
        {
            if (!_isDialogueActive)
            {
                return;
            }

            if (!_isWaitingForInput)
            {
                return;
            }

            // 隐藏选项
            if (_choicesContainer != null)
            {
                _choicesContainer.gameObject.SetActive(false);
            }

            // 跳转到下一个节点
            StartNode(_currentNode.NextNodeId);
        }

        private void ApplyTrigger(DialogueNode node)
        {
            switch (node.TriggerType)
            {
                case DialogueTriggerType.None:
                    break;
                case DialogueTriggerType.PlaySound:
                    // TODO: 播放音效
                    break;
                case DialogueTriggerType.PlayAnimation:
                    // TODO: 播放动画
                    break;
                case DialogueTriggerType.ShowImage:
                    // TODO: 显示图片
                    break;
                case DialogueTriggerType.ChangeScene:
                    // TODO: 切换场景
                    break;
                case DialogueTriggerType.TriggerEvent:
                    // TODO: 触发事件
                    break;
            }
        }

        public void EndDialogue()
        {
            _isDialogueActive = false;
            _isWaitingForInput = false;
            _currentDialogue = null;
            _currentNode = default;

            // 隐藏对话面板
            if (_dialoguePanel != null)
            {
                _dialoguePanel.SetActive(false);
            }

            // 隐藏选项
            if (_choicesContainer != null)
            {
                _choicesContainer.gameObject.SetActive(false);
            }

            OnDialogueEnded?.Invoke();

            Debug.Log("Dialogue ended");
        }

        private void Update()
        {
            // 处理输入
            if (_isDialogueActive && _isWaitingForInput)
            {
                if (Input.GetKeyDown(KeyCode.Space) || 
                    Input.GetKeyDown(KeyCode.Return) || 
                    Input.GetMouseButtonDown(0))
                {
                    AdvanceDialogue();
                }
            }
        }
    }
}
