using System;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

[Serializable]
public class Identity
{
    public string Name;
    public string Description;
    public Sprite Portrait;
    public RuntimeAnimatorController Controller;
    public DialogueData Dialogue;
    public List<string> WorldDialogues;

    [MinMaxRangeSlider(0, 300)]
    public Vector2 WorldDialogueFrequency;

    [NonSerialized]
    public Dictionary<DialogueData, RuntimeDialogueData> DialogueRuntimeDatas = new Dictionary<DialogueData, RuntimeDialogueData>();
}

public abstract class IdentityData : ScriptableObject
{
    public abstract Identity GetIdentity();
    public abstract IdentityFactory GetFactory();
}