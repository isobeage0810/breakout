using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class BallController : MonoBehaviour
{
    private const float BallRadius  = 0.1f;
    private const float ScreenW     = 4.0f;
    private const float ScreenH     = 3.0f;
    private const float PaddleHalfW = 0.5f;
    private const float PaddleHalfH = 0.05f;
    private const float BlockHalfW  = 0.3f;
    private const float BlockHalfH  = 0.1f;
    private const float Acceleration = 0.1f;
    private const float MaxSpeed     = 4.5f;

    private static readonly Vector2 LaunchVelocity = new Vector2(1.8f, -1.8f);

    private Vector2      velocity          = Vector2.zero;
    private bool         launched          = false;
    private float        launchAngleOffset = 0f;
    private Transform    paddle;
    private List<Block>  blocks;

    public void SetPaddle(Transform t)             => paddle = t;
    public void SetBlocks(List<Block> list)        => blocks = list;
    public void SetLaunchAngleOffset(float degrees) => launchAngleOffset = degrees;

    public void ResetBall()
    {
        velocity = Vector2.zero;
        launched = false;
        FollowPaddle();
    }

    void Update()
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying()) return;

        if (!launched)
        {
            FollowPaddle();
            var kb = Keyboard.current;
            if (kb != null && kb.spaceKey.wasPressedThisFrame)
                Launch();
            return;
        }

        Vector3 pos = transform.position;
        pos.x += velocity.x * Time.deltaTime;
        pos.y += velocity.y * Time.deltaTime;
        transform.position = pos;

        ReflectWalls();
        ReflectPaddle();
        CollideBlocks();
        CheckFallen();
        Accelerate();
    }

    void Launch()
    {
        float speedMult = SkillManager.Instance != null
            ? Mathf.Pow(1.15f, SkillManager.Instance.Get(SkillManager.BallSpeed))
            : 1f;

        var v = LaunchVelocity * speedMult;

        if (Mathf.Abs(launchAngleOffset) > 0.01f)
        {
            float rad = launchAngleOffset * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad), sin = Mathf.Sin(rad);
            v = new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
        }

        velocity = v;
        launched = true;
    }

    void Accelerate()
    {
        float speedMult = SkillManager.Instance != null
            ? Mathf.Pow(1.15f, SkillManager.Instance.Get(SkillManager.BallSpeed))
            : 1f;
        float effectiveMax = MaxSpeed * speedMult;
        float speed = velocity.magnitude;
        if (speed >= effectiveMax) return;
        speed    = Mathf.Min(speed + Acceleration * Time.deltaTime, effectiveMax);
        velocity = velocity.normalized * speed;
    }

    void FollowPaddle()
    {
        if (paddle == null) return;
        Vector3 pos = transform.position;
        pos.x = paddle.position.x;
        pos.y = paddle.position.y + PaddleHalfH + BallRadius;
        transform.position = pos;
    }

    void ReflectWalls()
    {
        Vector3 p = transform.position;

        if (p.x - BallRadius < -ScreenW)
        { p.x = -ScreenW + BallRadius; velocity.x =  Mathf.Abs(velocity.x); }
        else if (p.x + BallRadius > ScreenW)
        { p.x =  ScreenW - BallRadius; velocity.x = -Mathf.Abs(velocity.x); }

        if (p.y + BallRadius > ScreenH)
        { p.y =  ScreenH - BallRadius; velocity.y = -Mathf.Abs(velocity.y); }

        transform.position = p;
    }

    void ReflectPaddle()
    {
        if (paddle == null || velocity.y >= 0f) return;

        Vector3 b  = transform.position;
        Vector3 pv = paddle.position;
        float cx = Mathf.Clamp(b.x, pv.x - PaddleHalfW, pv.x + PaddleHalfW);
        float cy = Mathf.Clamp(b.y, pv.y - PaddleHalfH, pv.y + PaddleHalfH);
        float dx = b.x - cx, dy = b.y - cy;

        if (dx * dx + dy * dy < BallRadius * BallRadius)
        {
            velocity.y = Mathf.Abs(velocity.y);
            b.y = pv.y + PaddleHalfH + BallRadius + 0.001f;
            transform.position = b;
        }
    }

    void CollideBlocks()
    {
        if (blocks == null) return;

        bool piercing = SkillManager.Instance != null
            && SkillManager.Instance.Get(SkillManager.Piercing) > 0;

        Vector3 b = transform.position;
        for (int i = blocks.Count - 1; i >= 0; i--)
        {
            if (blocks[i] == null) { blocks.RemoveAt(i); continue; }

            Vector3 bl = blocks[i].transform.position;
            float cx = Mathf.Clamp(b.x, bl.x - BlockHalfW, bl.x + BlockHalfW);
            float cy = Mathf.Clamp(b.y, bl.y - BlockHalfH, bl.y + BlockHalfH);
            float dx = b.x - cx, dy = b.y - cy;

            if (dx * dx + dy * dy < BallRadius * BallRadius)
            {
                if (!piercing)
                {
                    float overlapX = BlockHalfW + BallRadius - Mathf.Abs(b.x - bl.x);
                    float overlapY = BlockHalfH + BallRadius - Mathf.Abs(b.y - bl.y);
                    if (overlapX < overlapY) velocity.x = -velocity.x;
                    else                     velocity.y = -velocity.y;
                }

                if (blocks[i].Hit())
                {
                    blocks.RemoveAt(i);
                    GameManager.Instance.BlockDestroyed();
                }
                break;
            }
        }
    }

    void CheckFallen()
    {
        if (transform.position.y < -ScreenH)
        {
            gameObject.SetActive(false);
            GameManager.Instance.BallLost();
        }
    }
}
