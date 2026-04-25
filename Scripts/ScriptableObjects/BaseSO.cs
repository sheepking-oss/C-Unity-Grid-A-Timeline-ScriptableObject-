using UnityEngine;

namespace TurnBasedTactics.ScriptableObjects
{
    public abstract class BaseSO : ScriptableObject
    {
        [SerializeField] protected string _id;
        [SerializeField] protected string _displayName;
        [SerializeField] [TextArea] protected string _description;
        [SerializeField] protected Sprite _icon;

        public string Id => _id;
        public string DisplayName => _displayName;
        public string Description => _description;
        public Sprite Icon => _icon;

        protected virtual void OnValidate()
        {
            if (string.IsNullOrEmpty(_id))
            {
                _id = System.Guid.NewGuid().ToString();
            }
        }
    }
}
