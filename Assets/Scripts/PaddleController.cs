using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 左右キーの入力でパドルを左右に移動させる。
/// </summary>
public class PaddleController : MonoBehaviour
{
    // 5 px/frame * 60 fps / 100 ppu = 3 units/sec
    private const float MoveSpeed  = 5.0f;  // 移動速度（unit/秒）
    private const float HalfWidth  = 0.5f;  // パドルの半幅 (100 px / 2 / 100 ppu)
    private const float ScreenEdge = 4.0f;  // 画面の半幅 (800 px / 2 / 100 ppu)

    void Update()
    {
        // ゲームがプレイ中でなければ操作を受け付けない
        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying()) return;

        var kb = Keyboard.current;
        if (kb == null) return;

        // 左右キーから移動方向を決定（-1: 左、+1: 右、0: 入力なし）
        float dir = 0f;
        if (kb.leftArrowKey.isPressed)  dir = -1f;
        if (kb.rightArrowKey.isPressed) dir =  1f;

        // 速度と経過時間から移動量を求め、画面外に出ないようクランプする
        Vector3 pos = transform.position;
        pos.x = Mathf.Clamp(
            pos.x + dir * MoveSpeed * Time.deltaTime,
            -ScreenEdge + HalfWidth,
             ScreenEdge - HalfWidth);
        transform.position = pos;
    }
}
