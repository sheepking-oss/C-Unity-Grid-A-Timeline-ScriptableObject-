using UnityEngine;
using System.Collections.Generic;

namespace TurnBasedTactics.ScriptableObjects
{
    [CreateAssetMenu(fileName = "NewDialogue", menuName = "TurnBasedTactics/Dialogue Data")]
    public class DialogueDataSO : BaseSO
    {
        [Header("对话节点")]
        [SerializeField] private List<DialogueNode> _dialogueNodes;
        [SerializeField] private int _startNodeIndex = 0;
        
        [Header("背景设置")]
        [SerializeField] private Sprite _backgroundImage;
        [SerializeField] private Color _backgroundColor = Color.black;

        public List<DialogueNode> DialogueNodes => _dialogueNodes;
        public int StartNodeIndex => _startNodeIndex;
        public Sprite BackgroundImage => _backgroundImage;
        public Color BackgroundColor => _backgroundColor;
    }

    [System.Serializable]
    public struct DialogueNode
    {
        public int NodeId;
        public CharacterDataSO Speaker;
        public string SpeakerName;
        [TextArea] public string DialogueText;
        public Sprite SpeakerPortrait;
        public DialoguePosition SpeakerPosition;
        public List<DialogueChoice> Choices;
        public int NextNodeId;
        public bool IsEndNode;
        public DialogueTriggerType TriggerType;
        public string TriggerParameter;
    }

    [System.Serializable]
    public struct DialogueChoice
    {
        public string ChoiceText;
        public int NextNodeId;
        public DialogueChoiceCondition Condition;
        public string ConditionParameter;
    }

    public enum DialoguePosition
    {
        Left,
        Center,
        Right
    }

    public enum DialogueTriggerType
    {
        None,
        PlaySound,
        PlayAnimation,
        ShowImage,
        ChangeScene,
        TriggerEvent
    }

    public enum DialogueChoiceCondition
    {
        None,
        HasItem,
        HasCompletedQuest,
        CharacterLevel,
        CharacterAffinity
    }
}
