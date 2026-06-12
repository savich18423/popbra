using UnityEngine;
using System.Collections;

public class Pistol : MonoBehaviour
{
    [Header("=== НАСТРОЙКИ ПИСТОЛЕТА ===")]
    public Transform firePoint;
    public float bulletSpeed = 60f;
    public float fireRate = 0.15f;
    public int maxAmmo = 12;
    public float reloadTime = 1.5f;
    public float bulletLifetime = 2f;
    public float bulletDamage = 10f;
    public float bulletSize = 0.15f;
    public Color bulletColor = Color.yellow;

    [Header("=== ЭФФЕКТЫ ===")]
    public float recoilAmount = 2f;
    public float muzzleFlashSize = 0.3f;
    public Color muzzleFlashColor = Color.red;

    private Camera playerCamera;
    private int currentAmmo;
    private bool isReloading;
    private float nextFireTime;
    private float defaultFOV;
    private float defaultCameraY;

    void Start()
    {
        currentAmmo = maxAmmo;
        playerCamera = Camera.main;
        
        if (playerCamera != null)
        {
            defaultFOV = playerCamera.fieldOfView;
            defaultCameraY = playerCamera.transform.localPosition.y;
        }
        
        if (firePoint == null)
        {
            firePoint = transform;
        }
        
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (isReloading) return;

        if (Input.GetMouseButtonDown(0) && Time.time >= nextFireTime && currentAmmo > 0)
        {
            Shoot();
        }

        if (Input.GetKeyDown(KeyCode.R) && currentAmmo < maxAmmo && !isReloading)
        {
            StartReload();
        }
    }

    void Shoot()
    {
        nextFireTime = Time.time + fireRate;
        currentAmmo--;
        
        // ОТДАЧА
        if (playerCamera != null)
        {
            Vector3 recoil = new Vector3(Random.Range(-recoilAmount, recoilAmount) / 10f, 
                                         Random.Range(-recoilAmount, recoilAmount) / 10f, 0);
            playerCamera.transform.localPosition += recoil;
            Invoke(nameof(ResetCameraPosition), 0.05f);
        }
        
        // ВСПЫШКА НА ДУЛЕ
        CreateMuzzleFlash();
        
        // СОЗДАНИЕ ПУЛИ
        CreateBullet();
        
        Debug.Log($"SHOT! Ammo: {currentAmmo}/{maxAmmo}");
    }

    void CreateBullet()
    {
        if (firePoint == null) return;
        
        // СОЗДАЕМ СФЕРУ (КРУЖОК) ДЛЯ ПУЛИ
        GameObject bullet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bullet.transform.localScale = Vector3.one * bulletSize;
        bullet.transform.position = firePoint.position;
        bullet.transform.rotation = Quaternion.identity;
        
        // ЦВЕТ ПУЛИ
        Renderer renderer = bullet.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.material = new Material(Shader.Find("Standard"));
            renderer.material.color = bulletColor;
            renderer.material.EnableKeyword("_EMISSION");
            renderer.material.SetColor("_EmissionColor", bulletColor);
        }
        
        // ФИЗИКА ПУЛИ
        Rigidbody rb = bullet.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.velocity = firePoint.forward * bulletSpeed;
        
        // ДОБАВЛЯЕМ КОМПОНЕНТ ПУЛИ
        BulletComponent bulletScript = bullet.AddComponent<BulletComponent>();
        bulletScript.damage = bulletDamage;
        bulletScript.lifetime = bulletLifetime;
        
        // УДАЛЯЕМ ЧЕРЕЗ ВРЕМЯ
        Destroy(bullet, bulletLifetime);
    }

    void CreateMuzzleFlash()
    {
        GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flash.transform.localScale = Vector3.one * muzzleFlashSize;
        flash.transform.position = firePoint.position;
        
        Renderer renderer = flash.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.material = new Material(Shader.Find("Standard"));
            renderer.material.color = muzzleFlashColor;
            renderer.material.EnableKeyword("_EMISSION");
            renderer.material.SetColor("_EmissionColor", muzzleFlashColor);
        }
        
        Destroy(flash, 0.05f);
        
        // ВРЕМЕННЫЙ СВЕТ
        GameObject lightObj = new GameObject("FlashLight");
        Light light = lightObj.AddComponent<Light>();
        light.type = LightType.Point;
        light.intensity = 3f;
        light.range = 2f;
        light.color = muzzleFlashColor;
        lightObj.transform.position = firePoint.position;
        Destroy(lightObj, 0.07f);
    }

    void StartReload()
    {
        StartCoroutine(ReloadCoroutine());
    }

    IEnumerator ReloadCoroutine()
    {
        isReloading = true;
        Debug.Log("RELOADING...");
        yield return new WaitForSeconds(reloadTime);
        currentAmmo = maxAmmo;
        isReloading = false;
        Debug.Log($"RELOAD COMPLETE! Ammo: {currentAmmo}/{maxAmmo}");
    }

    void ResetCameraPosition()
    {
        if (playerCamera != null)
        {
            Vector3 pos = playerCamera.transform.localPosition;
            playerCamera.transform.localPosition = new Vector3(0, defaultCameraY, pos.z);
        }
    }

    void OnGUI()
    {
        GUIStyle style = new GUIStyle();
        style.fontSize = 28;
        style.fontStyle = FontStyle.Bold;
        
        // АММУНИЦИЯ
        if (isReloading)
        {
            style.normal.textColor = Color.yellow;
            GUI.Label(new Rect(Screen.width - 200, Screen.height - 80, 200, 50), "RELOADING...", style);
        }
        else
        {
            style.normal.textColor = currentAmmo > 0 ? Color.green : Color.red;
            GUI.Label(new Rect(Screen.width - 180, Screen.height - 80, 180, 50), $"{currentAmmo} / {maxAmmo}", style);
        }
        
        // ПОДСКАЗКА
        GUIStyle smallStyle = new GUIStyle();
        smallStyle.fontSize = 14;
        smallStyle.normal.textColor = Color.gray;
        GUI.Label(new Rect(Screen.width - 180, Screen.height - 40, 180, 30), "LMB - Shoot | R - Reload", smallStyle);
    }
}

// ============== КОМПОНЕНТ ПУЛИ ==============
public class BulletComponent : MonoBehaviour
{
    public float damage = 10f;
    public float lifetime = 2f;
    
    void Start()
    {
        Destroy(gameObject, lifetime);
    }
    
    void OnCollisionEnter(Collision collision)
    {
        // ЭФФЕКТ ПОПАДАНИЯ
        GameObject hitMarker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        hitMarker.transform.localScale = Vector3.one * 0.1f;
        hitMarker.transform.position = transform.position;
        
        Renderer renderer = hitMarker.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.material = new Material(Shader.Find("Standard"));
            renderer.material.color = Color.red;
            renderer.material.EnableKeyword("_EMISSION");
            renderer.material.SetColor("_EmissionColor", Color.red);
        }
        
        Destroy(hitMarker, 0.1f);
        
        // ОТБРАСЫВАЕМ КУБ (ЕСЛИ ЕСТЬ)
        if (collision.gameObject.CompareTag("Destructible") || collision.gameObject.GetComponent<Rigidbody>() != null)
        {
            Rigidbody rb = collision.gameObject.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.AddForce(transform.forward * 300f);
            }
        }
        
        // КОРОТКАЯ ВСПЫШКА
        GameObject flash = new GameObject("HitFlash");
        Light light = flash.AddComponent<Light>();
        light.intensity = 2f;
        light.range = 1f;
        light.color = Color.yellow;
        flash.transform.position = transform.position;
        Destroy(flash, 0.05f);
        
        Destroy(gameObject);
    }
}