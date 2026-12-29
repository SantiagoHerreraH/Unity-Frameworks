using SilverPillar.Core;
using Sirenix.OdinInspector;
using System;
using UnityEngine;

namespace SilverPillar.Variables
{
    [Serializable]
    public class Variable_CachedScore : ICachedScore
    {
        public enum FunctionType
        {
            GetCalculatedValue,
            CalculateValue
        }

        [Header("Variable")]
        [SerializeField]
        private Variable m_Variable;
        [SerializeField]
        private FunctionType m_FunctionType;

        [Header("Value To Return If No Variable")]
        [SerializeField]
        private float m_DefaultValue = 0f;

        private GameObject m_GameObject;

        [SerializeField]
        private SelfType m_VariableControllerFromWho;

        [SerializeReference, ShowIf(nameof(m_VariableControllerFromWho), SelfType.CustomGameObject)]
        private IVariableController m_Controller;

        public float CalculateScore()
        {
            if (m_Controller != null && m_Controller.HasVariable(m_Variable))
            {
                switch (m_FunctionType)
                {
                    case FunctionType.GetCalculatedValue:
                        return m_Controller.GetCalculatedValue(m_Variable);
                    case FunctionType.CalculateValue:
                        return m_Controller.CalculateValue(m_Variable);
                    default:
                        break;
                }
            }

            return m_DefaultValue;
        }

        public bool SetGameObject(GameObject self)
        {
            m_GameObject = self;
            if (self != null)
            {
                if (m_VariableControllerFromWho == SelfType.ThisGameObject)
                {

                    self.TryGetComponent(out m_Controller);
                }
            }
            else
            {
                m_Controller = null;
            }

            return m_Controller != null;
        }

        public GameObject GetGameObject()
        {
            return m_GameObject;
        }

        public ICachedScore Clone()
        {
            return new Variable_CachedScore
            {
                m_Variable = this.m_Variable,
                m_DefaultValue = this.m_DefaultValue,
                m_GameObject = this.m_GameObject,
                m_Controller = this.m_Controller
            };
        }
    }
}
