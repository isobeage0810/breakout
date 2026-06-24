using System.Collections.Generic;
using UnityEngine;

public class SkillManager : MonoBehaviour
{
    public static SkillManager Instance { get; private set; }
    void Awake() => Instance = this;

    public const string PaddleExpand = "PaddleExpand";
    public const string BallSpeed    = "BallSpeed";
    public const string Piercing     = "Piercing";
    public const string MultiBall    = "MultiBall";
    public const string ExtraLife    = "ExtraLife";

    private readonly Dictionary<string, int> acquired = new Dictionary<string, int>();

    public int Get(string key) => acquired.TryGetValue(key, out int v) ? v : 0;
    public void Add(string key) => acquired[key] = Get(key) + 1;
}
