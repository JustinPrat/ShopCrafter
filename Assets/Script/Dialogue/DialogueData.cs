using Coffee.UIEffects;
using System;
using System.Collections.Generic;
using System.Reflection;
using TMPEffects.Databases.AnimationDatabase;
using TMPEffects.TMPAnimations;
using TNRD;
using TriInspector;
using Unity.VisualScripting;
using UnityEngine;

[CreateAssetMenu(fileName = "DialogueData", menuName = "ShopCrafter/Dialogue/DialogueData")]
[DeclareFoldoutGroup("texttool", Title = "Text Tool")]
[DeclareTabGroup("texttool/addremove")]
public class DialogueData : ScriptableObject
{
    public List<LineData> Lines = new List<LineData>();
    public bool HasQuestion;
    public bool HasNextDialogue;

    [TriInspector.ShowIf(nameof(HasQuestion))]
    public List<Answer> Answers = new List<Answer>();

    [TriInspector.ShowIf(nameof(HasNextDialogue))]
    public DialogueData NextDialogue;
    public DialogueData ReplaceMainDialogue;
    public UIEffectPreset EffectPreset;
    public ColorType ColorText;
    public RuntimeDialogueData GetRuntimeDialogue() { return new RuntimeDialogueData(this); }

#if UNITY_EDITOR
    [Group("texttool")]
    public TMPAnimationDatabase TMPAnimDatabase;

    public enum TMPType
    {
        Animation,
        Event,
        Color,
        Icon
    }

    public enum Position
    {
        FullText,
        Front,
        Back
    }

    [SerializeField, Group("texttool"), EnumToggleButtons()]
    private TMPType tmpType = TMPType.Animation;

    [Button(), Group("texttool/addremove"), Tab("ADD")]
    public void AddEffect (int lineIndex, Position addedPosition)
    {
        if (lineIndex < Lines.Count)
        {
            LineData line = Lines[lineIndex];
            string elementNameFront = "";
            string elementNameBack = "";

            if (tmpType == TMPType.Event)
            {
                elementNameFront = "";
                elementNameBack = "<?" + TMPEventName.ToString() + ">";
            }
            else if (tmpType == TMPType.Animation)
            {
                elementNameFront = "<" + TMPAnimationName + ">";
                elementNameBack = "</" + TMPAnimationName + ">";
            }
            else if (tmpType == TMPType.Color)
            {
                elementNameFront = "<color=#" + TMPColor.ToHexString() + ">";
                elementNameBack = "</color>";
            }
            else if (tmpType == TMPType.Icon)
            {
                elementNameFront = "<sprite name=\"" + TMPIconName + "\">";
            }

            switch (addedPosition)
            {
                case Position.Front:
                    line.Line = elementNameFront + elementNameBack + line.Line;
                    break;
                case Position.Back:
                    line.Line = line.Line + elementNameFront + elementNameBack;
                    break;
                case Position.FullText:
                    line.Line = elementNameFront + line.Line + elementNameBack;
                    break;
            }

            Lines[lineIndex] = line;
        }
    }

    [Button(), Group("texttool/addremove"), Tab("REMOVE")]
    public void RemoveEffect(int lineIndex)
    {
        if (lineIndex < Lines.Count)
        {
            LineData line = Lines[lineIndex];
            string elementNameFront = "";
            string elementNameBack = "";

            if (tmpType == TMPType.Event)
            {
                elementNameBack = "<?" + TMPEventName.ToString() + ">";
            }
            else if (tmpType == TMPType.Animation)
            {
                elementNameFront = "<" + TMPAnimationName + ">";
                elementNameBack = "</" + TMPAnimationName + ">";
                line.Line = line.Line.Replace(elementNameFront, "");
            }
            else if (tmpType == TMPType.Color)
            {
                elementNameFront = "<color=#" + TMPColor.ToHexString() + ">";
                elementNameBack = "</color>";
                line.Line = line.Line.Replace(elementNameFront, "");
            }

            line.Line = line.Line.Replace(elementNameBack, "");
            Lines[lineIndex] = line;
        }
    }

    [Dropdown(nameof(GetTMPAnimNames)), Group("texttool"), PropertySpace(SpaceAfter = 10), ShowIf(nameof(TMPTypeIsAnimation))]
    public string TMPAnimationName;

    [Group("texttool"), PropertySpace(SpaceAfter = 10), ShowIf(nameof(TMPTypeIsEvent))]
    public TMPEvents TMPEventName;

    [Group("texttool"), PropertySpace(SpaceAfter = 10), ShowIf(nameof(TMPTypeIsColor))]
    public Color TMPColor = Color.white;

    [TMPIconSelector, Group("texttool"), PropertySpace(SpaceAfter = 10), ShowIf(nameof(TMPTypeIsIcon))]
    public string TMPIconName;

    [Group("texttool"), PropertySpace(SpaceAfter = 10), ShowIf(nameof(TMPTypeIsIcon)), ReadOnly, PreviewObject]
    public Sprite preview;

    private bool TMPTypeIsEvent() => tmpType == TMPType.Event;
    private bool TMPTypeIsColor() => tmpType == TMPType.Color;
    private bool TMPTypeIsAnimation() => tmpType == TMPType.Animation;
    private bool TMPTypeIsIcon() => tmpType == TMPType.Icon;

    private string[] GetTMPAnimNames ()
    {
        if (TMPAnimDatabase == null)
            return new string[0];

        var type = TMPAnimDatabase.BasicAnimationDatabase.GetType();

        FieldInfo field = type.GetField("animations",
            BindingFlags.NonPublic | BindingFlags.Instance);

        if (field != null)
        {
            Dictionary<string, TMPAnimation> dictionnaire = field.GetValue(TMPAnimDatabase.BasicAnimationDatabase) as Dictionary<string, TMPAnimation>;

            if (dictionnaire != null) 
            {
                Dictionary<string, TMPAnimation>.KeyCollection keys = dictionnaire.Keys;
                return new List<string>(keys).ToArray();
            }
        }

        return new string[0];
    }

#endif
}

public class RuntimeDialogueData
{
    public List<Answer> RuntimeAnswers;
    private DialogueData dialogueData;

    public RuntimeDialogueData(DialogueData dialogue)
    {
        dialogueData = dialogue;
        Setup();
    }

    private void Setup()
    {
        RuntimeAnswers = new List<Answer>(dialogueData.Answers);
    }
}

[Serializable]
public class LineData
{
    [TextArea]
    public string Line;
    public EmotionData Emotion;
    public SerializableInterface<IRewardable> Reward;
}

[Serializable]
public class Answer
{
    [TextArea]
    public string Line;
    public DialogueData AnswerDialogueData;
    public SerializableInterface<IRewardable> Reward;
    public DialogueData ReplaceMainDialogue;
    public SerializableInterface<ICost> Cost;
    public bool Consumable;
}