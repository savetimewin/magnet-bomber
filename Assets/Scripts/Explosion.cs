using UnityEngine;
using System.Collections;

public class ExplosionEffect : MonoBehaviour
{
    private float duration;
    private float radius;
    private SpriteRenderer sr;
    
    public void Initialize(float explosionRadius, float explosionDuration)
    {
        radius = explosionRadius;
        duration = explosionDuration;
        sr = GetComponent<SpriteRenderer>();
        
        CircleCollider2D collider = gameObject.AddComponent<CircleCollider2D>();
        collider.isTrigger = true;
        
        // 【修改位置】直接设置碰撞器半径为最终爆炸半径，不受localScale影响
        // 因为碰撞器的radius是基于对象当前的localScale计算的
        // 所以当localScale为1时，radius应该设置为explosionRadius
        collider.radius = explosionRadius / transform.localScale.x;
        
        Rigidbody2D rb = gameObject.AddComponent<Rigidbody2D>();
        rb.isKinematic = true;
        
        StartCoroutine(PlayExplosionAnimation());
    }
    
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Bomb"))
        {
            Bomb bomb = other.GetComponent<Bomb>();
            if (bomb != null && !bomb.HasExploded())
            {
                Debug.Log($"爆炸效果接触到炸弹: {other.gameObject.name}，立即引爆！");
                bomb.TriggerExplosion();
            }
        }
    }
    
    IEnumerator PlayExplosionAnimation()
    {
        float elapsedTime = 0f;
        Vector3 startScale = Vector3.one * 0.5f;
        Vector3 endScale = Vector3.one * radius;
        
        transform.localScale = startScale;
        
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / duration;
            
            transform.localScale = Vector3.Lerp(startScale, endScale, progress);
            
            Color color = sr.color;
            color.a = Mathf.Lerp(0.8f, 0f, progress);
            sr.color = color;
            
            yield return null;
        }
        
        Destroy(gameObject);
    }
}