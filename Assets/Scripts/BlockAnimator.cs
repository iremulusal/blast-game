using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

public class BlockAnimator : MonoBehaviour
{
    public static BlockAnimator Instance { get; private set; }
    
    [Header("Timing")]
    public float fallDuration = 0.18f;
    public float destroyDuration = 0.12f;
    public float spawnDelay = 0.025f;
    public float powerUpCreateDuration = 0.2f;
    
    [Header("Rocket")]
    public float rocketBeamDuration = 0.12f;
    public float rocketBeamWidth = 0.4f;
    
    [Header("Disco")]
    public float discoMergeDuration = 0.3f;
    public float discoWaveSpeed = 8f;
    
    [Header("Screen Shake")]
    public float shakeIntensity = 0.1f;
    public float shakeDuration = 0.15f;
    
    // ==================== OBJECT POOLS ====================
    private List<GameObject> particlePool;
    private List<GameObject> beamPool;
    private List<GameObject> wavePool;
    
    private const int PARTICLE_POOL_SIZE = 60;
    private const int BEAM_POOL_SIZE = 16;
    private const int WAVE_POOL_SIZE = 4;
    
    // ==================== CACHED ====================
    private Dictionary<Block, Coroutine> activeSparkles;
    private WaitForSeconds waitSparkle;
    private WaitForSeconds waitFrame;
    private Camera mainCamera;
    private Vector3 cameraOriginalPos;
    private Transform cachedTransform;
    
    // Pre-allocated temp list
    private List<Block> tempBlockList;
    
    // ==================== SPRITES ====================
    private Sprite circleSprite;
    private Sprite beamSprite;
    private Sprite waveSprite;
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            cachedTransform = transform;
            Initialize();
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    private void Initialize()
    {
        activeSparkles = new Dictionary<Block, Coroutine>(32);
        waitSparkle = new WaitForSeconds(0.18f);
        waitFrame = new WaitForSeconds(0.016f);
        tempBlockList = new List<Block>(64);
        
        mainCamera = Camera.main;
        if (mainCamera != null)
            cameraOriginalPos = mainCamera.transform.position;
        
        CreateSprites();
        CreatePools();
    }
    
    private void CreateSprites()
    {
        // Soft circle for particles
        circleSprite = CreateCircleSprite(16);
        
        // Beam sprite (horizontal gradient)
        beamSprite = CreateBeamSprite(64, 16);
        
        // Wave sprite (ring)
        waveSprite = CreateRingSprite(32);
    }
    
    private void CreatePools()
    {
        particlePool = new List<GameObject>(PARTICLE_POOL_SIZE);
        beamPool = new List<GameObject>(BEAM_POOL_SIZE);
        wavePool = new List<GameObject>(WAVE_POOL_SIZE);
        
        for (int i = 0; i < PARTICLE_POOL_SIZE; i++)
            particlePool.Add(CreatePoolObject("Particle_" + i, circleSprite, 0.1f, 100));
        
        for (int i = 0; i < BEAM_POOL_SIZE; i++)
            beamPool.Add(CreatePoolObject("Beam_" + i, beamSprite, 1f, 99));
        
        for (int i = 0; i < WAVE_POOL_SIZE; i++)
            wavePool.Add(CreatePoolObject("Wave_" + i, waveSprite, 0.5f, 98));
    }
    
    private GameObject CreatePoolObject(string name, Sprite sprite, float scale, int sortOrder)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(cachedTransform);
        
        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortOrder;
        
        obj.transform.localScale = Vector3.one * scale;
        obj.SetActive(false);
        
        return obj;
    }
    

    public void AnimateRocket(Vector3 pos, bool horizontal, int cells, float cellSize, Action onComplete)
    {
        StartCoroutine(RocketBeamCoroutine(pos, horizontal, cells, cellSize, onComplete));
    }
    
    private IEnumerator RocketBeamCoroutine(Vector3 pos, bool horizontal, int cells, float cellSize, Action onComplete)
    {
        float totalLength = cells * cellSize;
        Vector3 dir = horizontal ? Vector3.right : Vector3.up;
        
        // İki yöne de beam gönder
        StartCoroutine(AnimateSingleBeam(pos, dir, totalLength * 0.5f, horizontal, Color.yellow));
        StartCoroutine(AnimateSingleBeam(pos, -dir, totalLength * 0.5f, horizontal, Color.yellow));
        
        // Particle trail
        int particleCount = cells * 2;
        for (int i = 0; i < particleCount; i++)
        {
            float t = ((float)i / particleCount - 0.5f) * 2f;
            Vector3 particlePos = pos + dir * t * totalLength * 0.5f;
            SpawnImpactParticle(particlePos, horizontal ? Vector3.up : Vector3.right, Color.yellow);
        }
        
        // Mini shake
        TriggerScreenShake(0.05f, 0.08f);
        
        yield return new WaitForSeconds(rocketBeamDuration);
        onComplete?.Invoke();
    }
    
    private IEnumerator AnimateSingleBeam(Vector3 start, Vector3 dir, float length, bool horizontal, Color color)
    {
        GameObject beam = GetFromPool(beamPool);
        if (beam == null) yield break;
        
        beam.SetActive(true);
        Transform t = beam.transform;
        SpriteRenderer sr = beam.GetComponent<SpriteRenderer>();
        
        // Rotate beam to face direction
        float angle = horizontal ? (dir.x > 0 ? 0 : 180) : (dir.y > 0 ? 90 : -90);
        t.rotation = Quaternion.Euler(0, 0, angle);
        t.position = start;
        
        if (sr != null)
        {
            sr.color = new Color(color.r, color.g, color.b, 0.9f);
        }
        
        float elapsed = 0f;
        while (elapsed < rocketBeamDuration)
        {
            elapsed += Time.deltaTime;
            float p = elapsed / rocketBeamDuration;
            
            // Beam uzar ve ilerler
            float currentLength = Mathf.Lerp(0f, length, EaseOutQuad(Mathf.Min(p * 2f, 1f)));
            float fade = p > 0.5f ? 1f - (p - 0.5f) * 2f : 1f;
            
            t.position = start + dir * currentLength * 0.5f;
            t.localScale = new Vector3(currentLength, rocketBeamWidth * fade, 1f);
            
            if (sr != null)
            {
                Color c = color;
                c.a = 0.9f * fade;
                sr.color = c;
            }
            
            yield return null;
        }
        
        ReturnToPool(beam);
    }
    
    private void SpawnImpactParticle(Vector3 pos, Vector3 perpDir, Color color)
    {
        for (int i = 0; i < 2; i++)
        {
            GameObject p = GetFromPool(particlePool);
            if (p == null) continue;
            
            p.transform.position = pos;
            p.SetActive(true);
            
            SpriteRenderer sr = p.GetComponent<SpriteRenderer>();
            if (sr != null) sr.color = color;
            
            Vector3 vel = perpDir * (i == 0 ? 1f : -1f) * UnityEngine.Random.Range(1.5f, 2.5f);
            StartCoroutine(AnimateParticle(p, vel, 0.2f));
        }
    }
    
    // ==================== BOMB EXPLOSION ====================
    
    public void AnimateBomb(Vector3 pos, Action onComplete)
    {
        StartCoroutine(BombCoroutine(pos, onComplete));
    }
    
    private IEnumerator BombCoroutine(Vector3 pos, Action onComplete)
    {
        // Shockwave
        GameObject wave = GetFromPool(wavePool);
        if (wave != null)
        {
            wave.transform.position = pos;
            wave.SetActive(true);
            StartCoroutine(AnimateWave(wave, new Color(1f, 0.6f, 0.2f), 0.25f, 2.5f));
        }
        
        // Particle burst
        for (int i = 0; i < 12; i++)
        {
            float angle = (float)i / 12f * Mathf.PI * 2f;
            Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
            
            GameObject p = GetFromPool(particlePool);
            if (p != null)
            {
                p.transform.position = pos;
                p.SetActive(true);
                
                SpriteRenderer sr = p.GetComponent<SpriteRenderer>();
                if (sr != null) sr.color = new Color(1f, 0.6f, 0.2f);
                
                StartCoroutine(AnimateParticle(p, dir * UnityEngine.Random.Range(3f, 5f), 0.25f));
            }
        }
        
        TriggerScreenShake(0.08f, 0.12f);
        
        yield return new WaitForSeconds(0.15f);
        onComplete?.Invoke();
    }
    
    // ==================== DISCO + DISCO MERGE ====================
  
    public void AnimateDiscoDiscoMerge(Block a, Block b, Vector3 center, Action onComplete)
    {
        StartCoroutine(DiscoDiscoCoroutine(a, b, center, onComplete));
    }
    
    private IEnumerator DiscoDiscoCoroutine(Block a, Block b, Vector3 center, Action onComplete)
    {
        if (a == null || b == null)
        {
            onComplete?.Invoke();
            yield break;
        }
        
        StopPowerUpSparkle(a);
        StopPowerUpSparkle(b);
        
        Transform tA = a.transform;
        Transform tB = b.transform;
        Vector3 startA = tA.position;
        Vector3 startB = tB.position;
        Vector3 origScaleA = tA.localScale;
        Vector3 origScaleB = tB.localScale;
        SpriteRenderer srA = a.spriteRenderer;
        SpriteRenderer srB = b.spriteRenderer;
        
        float pullDuration = discoMergeDuration * 0.6f;
        float elapsed = 0f;
        
        while (elapsed < pullDuration)
        {
            elapsed += Time.deltaTime;
            float p = elapsed / pullDuration;
            float eased = EaseInOutQuad(p);
            
            if (a != null)
            {
                tA.position = Vector3.Lerp(startA, center, eased);
                tA.Rotate(0, 0, 400 * Time.deltaTime);
                tA.localScale = origScaleA * (1f - p * 0.3f);
            }
            
            if (b != null)
            {
                tB.position = Vector3.Lerp(startB, center, eased);
                tB.Rotate(0, 0, -400 * Time.deltaTime);
                tB.localScale = origScaleB * (1f - p * 0.3f);
            }
            
            yield return null;
        }
   
        Sprite originalSprite = null;
        if (a != null && srA != null)
        {
            originalSprite = srA.sprite;
            
            if (SpriteManager.Instance != null && SpriteManager.Instance.disco_default != null)
            {
                srA.sprite = SpriteManager.Instance.disco_default;
            }
            
            tA.localScale = origScaleA * 1.8f; 
            tA.rotation = Quaternion.identity; 
            srA.color = Color.white;
        }
        
        if (b != null)
        {
            tB.localScale = Vector3.zero;
            if (srB != null) srB.color = new Color(1, 1, 1, 0); 
        }
        
        SpawnFlash(center, Color.white, 0.15f);
        
        Color[] rainbowColors = {
            Color.red, new Color(1f, 0.5f, 0f), Color.yellow,
            Color.green, Color.cyan, Color.blue, Color.magenta
        };
        
        for (int i = 0; i < 3; i++)
        {
            GameObject wave = GetFromPool(wavePool);
            if (wave != null)
            {
                wave.transform.position = center;
                wave.SetActive(true);
                Color waveColor = rainbowColors[i % rainbowColors.Length];
                StartCoroutine(AnimateWave(wave, waveColor, 0.4f + i * 0.1f, 4f + i * 1f));
            }
            yield return new WaitForSeconds(0.05f);
        }
        
        // Particle burst
        for (int i = 0; i < 20; i++)
        {
            float angle = (float)i / 20f * Mathf.PI * 2f;
            Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
            
            GameObject p = GetFromPool(particlePool);
            if (p != null)
            {
                p.transform.position = center;
                p.SetActive(true);
                
                SpriteRenderer sr = p.GetComponent<SpriteRenderer>();
                if (sr != null) sr.color = rainbowColors[i % rainbowColors.Length];
                
                StartCoroutine(AnimateParticle(p, dir * UnityEngine.Random.Range(4f, 6f), 0.35f));
            }
        }
        
        TriggerScreenShake(0.15f, 0.2f);
        
        float shrinkDuration = 0.2f;
        elapsed = 0f;
        Vector3 bigScale = origScaleA * 1.5f;
        
        while (elapsed < shrinkDuration)
        {
            elapsed += Time.deltaTime;
            float p = elapsed / shrinkDuration;
            
            if (a != null)
            {
                tA.localScale = bigScale * (1f - p);
                tA.Rotate(0, 0, 200 * Time.deltaTime);
            }
            
            yield return null;
        }
        
        yield return new WaitForSeconds(0.1f);
        onComplete?.Invoke();
    }
    
    private void SpawnFlash(Vector3 pos, Color color, float duration)
    {
        GameObject wave = GetFromPool(wavePool);
        if (wave == null) return;
        
        wave.transform.position = pos;
        wave.SetActive(true);
        StartCoroutine(AnimateFlash(wave, color, duration));
    }
    
    private IEnumerator AnimateFlash(GameObject obj, Color color, float duration)
    {
        Transform t = obj.transform;
        SpriteRenderer sr = obj.GetComponent<SpriteRenderer>();
        
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float p = elapsed / duration;
            
            t.localScale = Vector3.one * (0.5f + p * 2f);
            
            if (sr != null)
            {
                Color c = color;
                c.a = 1f - p;
                sr.color = c;
            }
            
            yield return null;
        }
        
        ReturnToPool(obj);
    }
    
    // ==================== DISCO + ROCKET/BOMB ====================
    
    public void AnimateDiscoActivation(Block disco, List<Block> targets, Color color, Action onComplete)
    {
        StartCoroutine(DiscoActivationCoroutine(disco, targets, color, onComplete));
    }
    
    private IEnumerator DiscoActivationCoroutine(Block disco, List<Block> targets, Color color, Action onComplete)
    {
        if (disco == null)
        {
            onComplete?.Invoke();
            yield break;
        }
        
        Vector3 discoPos = disco.transform.position;
        SpriteRenderer discoSr = disco.spriteRenderer;
        
        // Disco pulse
        if (discoSr != null)
        {
            StartCoroutine(PulseSprite(disco.transform, disco.transform.localScale, 3, 0.1f));
        }
        
        yield return new WaitForSeconds(0.15f);
        
        int sent = 0;
        int arrived = 0;
        
        for (int i = 0; i < targets.Count; i++)
        {
            Block target = targets[i];
            if (target == null || target == disco) continue;
            
            sent++;
            StartCoroutine(AnimateEnergyToTarget(discoPos, target.transform.position, color, 0.15f, () => arrived++));
            
            if (i % 3 == 0)
                yield return waitFrame;
        }
        
        while (arrived < sent)
            yield return null;
        
        yield return new WaitForSeconds(0.05f);
        onComplete?.Invoke();
    }
    
    private IEnumerator AnimateEnergyToTarget(Vector3 start, Vector3 end, Color color, float duration, Action onArrive)
    {
        GameObject p = GetFromPool(particlePool);
        if (p == null)
        {
            onArrive?.Invoke();
            yield break;
        }
        
        p.transform.position = start;
        p.SetActive(true);
        p.transform.localScale = Vector3.one * 0.15f;
        
        SpriteRenderer sr = p.GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = color;
        
        Transform t = p.transform;
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float prog = elapsed / duration;
            
            t.position = Vector3.Lerp(start, end, EaseOutQuad(prog));
            t.localScale = Vector3.one * 0.15f * (1f + Mathf.Sin(prog * Mathf.PI) * 0.5f);
            
            yield return null;
        }
        
        // Varış efekti
        if (sr != null) sr.color = Color.white;
        t.localScale = Vector3.one * 0.25f;
        
        StartCoroutine(AnimateParticle(p, Vector3.zero, 0.1f));
        onArrive?.Invoke();
    }
    
    private IEnumerator PulseSprite(Transform t, Vector3 origScale, int count, float interval)
    {
        for (int i = 0; i < count; i++)
        {
            float elapsed = 0f;
            while (elapsed < interval * 0.5f)
            {
                elapsed += Time.deltaTime;
                float p = elapsed / (interval * 0.5f);
                if (t != null)
                    t.localScale = origScale * (1f + p * 0.15f);
                yield return null;
            }
            
            elapsed = 0f;
            while (elapsed < interval * 0.5f)
            {
                elapsed += Time.deltaTime;
                float p = elapsed / (interval * 0.5f);
                if (t != null)
                    t.localScale = origScale * (1.15f - p * 0.15f);
                yield return null;
            }
        }
        
        if (t != null)
            t.localScale = origScale;
    }
    
    // ==================== POWER-UP MERGE (GENERIC) ====================
    
    public void AnimatePowerUpMerge(Block a, Block b, Vector3 center, CombinationType comboType, Action onComplete)
    {
        if (comboType == CombinationType.DiscoDisco)
        {
            AnimateDiscoDiscoMerge(a, b, center, onComplete);
        }
        else
        {
            StartCoroutine(GenericMergeCoroutine(a, b, center, comboType, onComplete));
        }
    }
    
    private IEnumerator GenericMergeCoroutine(Block a, Block b, Vector3 center, CombinationType comboType, Action onComplete)
    {
        if (a == null || b == null)
        {
            onComplete?.Invoke();
            yield break;
        }
        
        StopPowerUpSparkle(a);
        StopPowerUpSparkle(b);
        
        Transform tA = a.transform;
        Transform tB = b.transform;
        Vector3 startA = tA.position;
        Vector3 startB = tB.position;
        Vector3 origScaleA = tA.localScale;
        Vector3 origScaleB = tB.localScale;
        
        Color comboColor = GetComboColor(comboType);
        
        float duration = 0.2f;
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float p = elapsed / duration;
            float eased = EaseInOutQuad(p);
            
            if (a != null)
            {
                tA.position = Vector3.Lerp(startA, center, eased);
                tA.Rotate(0, 0, 360 * Time.deltaTime);
                tA.localScale = origScaleA * (1f - p * 0.5f);
            }
            
            if (b != null)
            {
                tB.position = Vector3.Lerp(startB, center, eased);
                tB.Rotate(0, 0, -360 * Time.deltaTime);
                tB.localScale = origScaleB * (1f - p * 0.5f);
            }
            
            yield return null;
        }
        
        // Impact
        GameObject wave = GetFromPool(wavePool);
        if (wave != null)
        {
            wave.transform.position = center;
            wave.SetActive(true);
            StartCoroutine(AnimateWave(wave, comboColor, 0.2f, 1.5f));
        }
        
        // Particles
        for (int i = 0; i < 8; i++)
        {
            float angle = (float)i / 8f * Mathf.PI * 2f;
            Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
            
            GameObject p = GetFromPool(particlePool);
            if (p != null)
            {
                p.transform.position = center;
                p.SetActive(true);
                
                SpriteRenderer sr = p.GetComponent<SpriteRenderer>();
                if (sr != null) sr.color = comboColor;
                
                StartCoroutine(AnimateParticle(p, dir * 3f, 0.2f));
            }
        }
        
        TriggerScreenShake(0.06f, 0.1f);
        
        yield return new WaitForSeconds(0.1f);
        onComplete?.Invoke();
    }
    
    private Color GetComboColor(CombinationType type)
    {
        switch (type)
        {
            case CombinationType.RocketRocket: return Color.yellow;
            case CombinationType.BombBomb: return new Color(1f, 0.4f, 0.1f);
            case CombinationType.RocketBomb: return new Color(1f, 0.6f, 0.2f);
            case CombinationType.DiscoRocket: return Color.cyan;
            case CombinationType.DiscoBomb: return Color.magenta;
            default: return Color.white;
        }
    }
    
    // ==================== COMMON ANIMATIONS ====================
    
    private IEnumerator AnimateWave(GameObject obj, Color color, float duration, float maxScale)
    {
        Transform t = obj.transform;
        SpriteRenderer sr = obj.GetComponent<SpriteRenderer>();
        
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float p = elapsed / duration;
            
            t.localScale = Vector3.one * Mathf.Lerp(0.1f, maxScale, EaseOutQuad(p));
            
            if (sr != null)
            {
                Color c = color;
                c.a = 0.7f * (1f - EaseInQuad(p));
                sr.color = c;
            }
            
            yield return null;
        }
        
        ReturnToPool(obj);
    }
    
    private IEnumerator AnimateParticle(GameObject obj, Vector3 velocity, float duration)
    {
        Transform t = obj.transform;
        SpriteRenderer sr = obj.GetComponent<SpriteRenderer>();
        Vector3 startPos = t.position;
        Color startColor = sr != null ? sr.color : Color.white;
        Vector3 startScale = t.localScale;
        
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float p = elapsed / duration;
            
            // Hareket (gravity ile)
            t.position = startPos + velocity * elapsed - Vector3.up * 3f * elapsed * elapsed;
            t.localScale = startScale * (1f - p);
            
            if (sr != null)
            {
                Color c = startColor;
                c.a = 1f - p;
                sr.color = c;
            }
            
            yield return null;
        }
        
        ReturnToPool(obj);
    }
    
    // ==================== SCREEN SHAKE ====================
    
    public void TriggerScreenShake(float intensity = -1f, float duration = -1f)
    {
        if (mainCamera == null) return;
        if (intensity < 0) intensity = shakeIntensity;
        if (duration < 0) duration = shakeDuration;
        
        StartCoroutine(ScreenShakeCoroutine(intensity, duration));
    }
    
    private IEnumerator ScreenShakeCoroutine(float intensity, float duration)
    {
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float p = 1f - (elapsed / duration);
            
            Vector2 offset = UnityEngine.Random.insideUnitCircle * intensity * p;
            mainCamera.transform.position = cameraOriginalPos + new Vector3(offset.x, offset.y, 0);
            
            yield return null;
        }
        
        mainCamera.transform.position = cameraOriginalPos;
    }
    
    // ==================== DESTROY / FALL / SPAWN ====================
    
    public void AnimateDestroy(Block block, Action onComplete)
    {
        if (block == null)
        {
            onComplete?.Invoke();
            return;
        }
        
        StopPowerUpSparkle(block);
        StartCoroutine(DestroyCoroutine(block, onComplete));
    }
    
    private IEnumerator DestroyCoroutine(Block block, Action onComplete)
    {
        Transform t = block.transform;
        SpriteRenderer sr = block.spriteRenderer;
        Vector3 origScale = t.localScale;
        Color origColor = sr != null ? sr.color : Color.white;
        
        // Particle burst
        for (int i = 0; i < 4; i++)
        {
            float angle = (float)i / 4f * Mathf.PI * 2f + UnityEngine.Random.Range(-0.3f, 0.3f);
            Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
            
            GameObject p = GetFromPool(particlePool);
            if (p != null)
            {
                p.transform.position = t.position;
                p.SetActive(true);
                
                SpriteRenderer psr = p.GetComponent<SpriteRenderer>();
                if (psr != null) psr.color = origColor;
                
                StartCoroutine(AnimateParticle(p, dir * UnityEngine.Random.Range(2f, 3f), 0.2f));
            }
        }
        
        float elapsed = 0f;
        while (elapsed < destroyDuration)
        {
            elapsed += Time.deltaTime;
            float p = elapsed / destroyDuration;
            
            if (block != null)
            {
                // Pop efekti
                float scale = p < 0.2f ? 1f + p * 0.5f : (1.1f) * (1f - (p - 0.2f) / 0.8f);
                t.localScale = origScale * Mathf.Max(0, scale);
                
                if (sr != null)
                {
                    Color c = origColor;
                    c.a = 1f - p;
                    sr.color = c;
                }
            }
            
            yield return null;
        }
        
        onComplete?.Invoke();
    }
    
    public void AnimateFall(Block block, Vector3 target, Action onComplete)
    {
        if (block == null)
        {
            onComplete?.Invoke();
            return;
        }
        StartCoroutine(FallCoroutine(block, target, onComplete));
    }
    
    private IEnumerator FallCoroutine(Block block, Vector3 target, Action onComplete)
    {
        Transform t = block.transform;
        Vector3 start = t.position;
        Vector3 origScale = t.localScale;
        
        float dist = Vector3.Distance(start, target);
        float duration = Mathf.Clamp(fallDuration * Mathf.Sqrt(dist * 0.5f), 0.08f, 0.25f);
        
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float p = Mathf.Clamp01(elapsed / duration);
            
            if (block != null)
                t.position = Vector3.Lerp(start, target, EaseInQuad(p));
            
            yield return null;
        }
        
        if (block != null)
        {
            t.position = target;
            
            // Bounce
            StartCoroutine(BounceCoroutine(t, origScale));
        }
        
        onComplete?.Invoke();
    }
    
    private IEnumerator BounceCoroutine(Transform t, Vector3 origScale)
    {
        float elapsed = 0f;
        float duration = 0.1f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float p = elapsed / duration;
            
            float squash = Mathf.Sin(p * Mathf.PI) * 0.15f;
            t.localScale = new Vector3(
                origScale.x * (1f + squash),
                origScale.y * (1f - squash),
                origScale.z
            );
            
            yield return null;
        }
        
        t.localScale = origScale;
    }
    
    public void AnimateSpawn(Block block, Vector3 start, Vector3 target, Action onComplete)
    {
        if (block == null)
        {
            onComplete?.Invoke();
            return;
        }
        StartCoroutine(SpawnCoroutine(block, start, target, onComplete));
    }
    
    private IEnumerator SpawnCoroutine(Block block, Vector3 start, Vector3 target, Action onComplete)
    {
        Transform t = block.transform;
        t.position = start;
        
        float elapsed = 0f;
        while (elapsed < fallDuration)
        {
            elapsed += Time.deltaTime;
            float p = Mathf.Clamp01(elapsed / fallDuration);
            
            if (block != null)
                t.position = Vector3.Lerp(start, target, EaseInQuad(p));
            
            yield return null;
        }
        
        if (block != null)
            t.position = target;
        
        onComplete?.Invoke();
    }
    
    public void AnimatePowerUpCreation(Block powerUp, Action onComplete)
    {
        if (powerUp == null)
        {
            onComplete?.Invoke();
            return;
        }
        StartCoroutine(PowerUpCreateCoroutine(powerUp, onComplete));
    }
    
    private IEnumerator PowerUpCreateCoroutine(Block powerUp, Action onComplete)
    {
        Transform t = powerUp.transform;
        Vector3 origScale = t.localScale;
        
        t.localScale = Vector3.zero;
        
        // Particle burst
        for (int i = 0; i < 6; i++)
        {
            float angle = (float)i / 6f * Mathf.PI * 2f;
            Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
            
            GameObject p = GetFromPool(particlePool);
            if (p != null)
            {
                p.transform.position = t.position;
                p.SetActive(true);
                
                SpriteRenderer sr = p.GetComponent<SpriteRenderer>();
                if (sr != null) sr.color = Color.white;
                
                StartCoroutine(AnimateParticle(p, dir * 2f, 0.15f));
            }
        }
        
        float elapsed = 0f;
        while (elapsed < powerUpCreateDuration)
        {
            elapsed += Time.deltaTime;
            float p = elapsed / powerUpCreateDuration;
            
            if (powerUp != null)
            {
                t.localScale = origScale * EaseOutBack(p);
            }
            
            yield return null;
        }
        
        if (powerUp != null)
        {
            t.localScale = origScale;
            StartPowerUpSparkle(powerUp);
        }
        
        onComplete?.Invoke();
    }
    
    // ==================== SPARKLE ====================
    
    public void StartPowerUpSparkle(Block powerUp)
    {
        if (powerUp == null || activeSparkles.ContainsKey(powerUp)) return;
        Coroutine c = StartCoroutine(SparkleLoop(powerUp));
        activeSparkles[powerUp] = c;
    }
    
    public void StopPowerUpSparkle(Block powerUp)
    {
        if (powerUp == null) return;
        if (activeSparkles.TryGetValue(powerUp, out Coroutine c))
        {
            if (c != null) StopCoroutine(c);
            activeSparkles.Remove(powerUp);
        }
    }
    
    private IEnumerator SparkleLoop(Block powerUp)
    {
        while (powerUp != null && powerUp.gameObject != null)
        {
            Vector2 offset = UnityEngine.Random.insideUnitCircle * 0.3f;
            
            GameObject p = GetFromPool(particlePool);
            if (p != null)
            {
                p.transform.position = powerUp.transform.position + new Vector3(offset.x, offset.y, 0);
                p.transform.localScale = Vector3.one * 0.06f;
                p.SetActive(true);
                
                SpriteRenderer sr = p.GetComponent<SpriteRenderer>();
                if (sr != null) sr.color = new Color(1f, 1f, 1f, 0.7f);
                
                StartCoroutine(AnimateSparkle(p));
            }
            
            yield return waitSparkle;
        }
        
        if (powerUp != null)
            activeSparkles.Remove(powerUp);
    }
    
    private IEnumerator AnimateSparkle(GameObject obj)
    {
        Transform t = obj.transform;
        SpriteRenderer sr = obj.GetComponent<SpriteRenderer>();
        
        float elapsed = 0f;
        float duration = 0.3f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float p = elapsed / duration;
            
            t.position += Vector3.up * Time.deltaTime * 0.3f;
            t.localScale = Vector3.one * 0.06f * Mathf.Sin(p * Mathf.PI);
            
            if (sr != null)
            {
                Color c = sr.color;
                c.a = 0.7f * (1f - p);
                sr.color = c;
            }
            
            yield return null;
        }
        
        ReturnToPool(obj);
    }
    
    // ==================== POOLING ====================
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private GameObject GetFromPool(List<GameObject> pool)
    {
        for (int i = 0; i < pool.Count; i++)
        {
            if (!pool[i].activeInHierarchy)
                return pool[i];
        }
        return null;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void ReturnToPool(GameObject obj)
    {
        if (obj != null)
            obj.SetActive(false);
    }
    
    // ==================== EASING ====================
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private float EaseInQuad(float t) => t * t;
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private float EaseOutQuad(float t) => 1f - (1f - t) * (1f - t);
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private float EaseInOutQuad(float t) => t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }
    
    // ==================== SPRITE GENERATION ====================
    
    private Sprite CreateCircleSprite(int res)
    {
        Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        Color[] cols = new Color[res * res];
        float center = res * 0.5f;
        
        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                float alpha = Mathf.Clamp01(1f - dist / center);
                alpha *= alpha;
                cols[y * res + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        
        tex.SetPixels(cols);
        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        return Sprite.Create(tex, new Rect(0, 0, res, res), Vector2.one * 0.5f, res);
    }
    
    private Sprite CreateBeamSprite(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color[] cols = new Color[width * height];
        
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float xNorm = (float)x / width;
                float yNorm = (float)y / height;
                
                // Center brightness
                float yAlpha = 1f - Mathf.Abs(yNorm - 0.5f) * 2f;
                yAlpha = Mathf.Pow(yAlpha, 0.5f);
                
                // Fade towards edges
                float xAlpha = Mathf.Min(xNorm * 4f, (1f - xNorm) * 4f, 1f);
                
                cols[y * width + x] = new Color(1f, 1f, 1f, xAlpha * yAlpha);
            }
        }
        
        tex.SetPixels(cols);
        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), width);
    }
    
    private Sprite CreateRingSprite(int res)
    {
        Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        Color[] cols = new Color[res * res];
        float center = res * 0.5f;
        float thickness = res * 0.12f;
        float ringRadius = center - thickness;
        
        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                float ringDist = Mathf.Abs(dist - ringRadius);
                float alpha = Mathf.Clamp01(1f - ringDist / thickness);
                alpha *= alpha;
                cols[y * res + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        
        tex.SetPixels(cols);
        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        return Sprite.Create(tex, new Rect(0, 0, res, res), Vector2.one * 0.5f, res);
    }
}