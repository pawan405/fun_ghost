using UnityEngine;
public class ItemData : ScriptableObject
{
    public string id, description;
    public int model;
}
public interface IInteractable { void Use(); }
public class Relic : IInteractable
{
    public ItemData item;
    public Transform root;
    public System.Action action;
    public bool reusable;
    public void Use() => action();
}
