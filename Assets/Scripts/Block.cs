using UnityEngine;

public class Block : MonoBehaviour
{
    /// <summary>ボールがヒットしたときの処理。ブロックが破壊されたら true を返す。</summary>
    public virtual bool Hit()
    {
        Destroy(gameObject);
        return true;
    }
}
