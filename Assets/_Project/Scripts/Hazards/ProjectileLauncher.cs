using UnityEngine;

namespace RagDoll.Hazards
{
    /// <summary>
    /// La caja de costuras del dibujo: lanza proyectiles hacia ARRIBA (la direccion "up" del
    /// punto de salida) para que parezca lluvia.
    ///
    /// Cada disparo saca una cantidad aleatoria de proyectiles (entre minProjectiles y
    /// maxProjectiles) AL MISMO TIEMPO, y cada uno aparece en un punto al azar dentro de la zona de
    /// salida (un rectangulo que se ve en el editor como un cuadro cian). El tiempo hasta el
    /// siguiente disparo tambien es aleatorio (entre minInterval y maxInterval).
    ///
    /// Solo se encarga de DISPARAR; lo que pasa despues (caer, chocar, matar) es de RainProjectile.
    ///
    /// Uso: ponlo en el objeto de la caja, asigna el prefab con RainProjectile y ajusta la zona
    /// de salida (spawnSize / spawnOffset) para que cubra la caja. Si quieres, usa un hijo vacio
    /// como punto de salida (muzzle); si no hay muzzle usa el propio transform.
    /// </summary>
    public class ProjectileLauncher : MonoBehaviour
    {
        [SerializeField] private RainProjectile projectilePrefab;
        [SerializeField] private Transform muzzle;

        [Header("Sonido")]
        [SerializeField] private AudioClip fireSound;   // suena una vez por cada disparo de agujas
        [SerializeField, Range(0f, 1f)] private float soundVolume = 1f;

        [Header("Cadencia")]
        [SerializeField] private float minInterval = 0.8f;
        [SerializeField] private float maxInterval = 1.5f;
        [SerializeField] private float initialDelay = 0f;
        [SerializeField] private int minProjectiles = 1;
        [SerializeField] private int maxProjectiles = 3;

        [Header("Patron (opcional)")]
        [Tooltip("Si esta activo, ignora la cadencia de arriba: sale una aguja a la vez, de izquierda a derecha por la zona de salida.")]
        [SerializeField] private bool usePattern = false;
        [SerializeField] private int patternCount = 6;               // agujas por pasada
        [SerializeField] private float patternStepDelay = 0.05f;     // espera entre una aguja y la siguiente
        [SerializeField] private float patternRestartDelay = 0.2f;   // espera despues de la ultima, antes de repetir

        [Header("Zona de salida")]
        [SerializeField] private Vector2 spawnSize = new Vector2(2f, 0.5f);
        [SerializeField] private Vector2 spawnOffset = Vector2.zero;

        [Header("Lanzamiento")]
        [SerializeField] private float launchSpeed = 8f;
        [SerializeField] private float speedVariance = 0f;
        [SerializeField] private float spreadAngle = 0f;

        private Collider2D[] ownColliders;
        private AudioSource audioSource;
        private float nextFireTime;
        private int patternIndex;

        private Transform Origin => muzzle != null ? muzzle : transform;

        private void OnValidate()
        {
            minInterval = Mathf.Max(0f, minInterval);
            maxInterval = Mathf.Max(minInterval, maxInterval);
            minProjectiles = Mathf.Max(0, minProjectiles);
            maxProjectiles = Mathf.Max(minProjectiles, maxProjectiles);
            spawnSize = new Vector2(Mathf.Max(0f, spawnSize.x), Mathf.Max(0f, spawnSize.y));
            patternCount = Mathf.Max(1, patternCount);
            patternStepDelay = Mathf.Max(0f, patternStepDelay);
            patternRestartDelay = Mathf.Max(0f, patternRestartDelay);
        }

        private void Awake()
        {
            ownColliders = GetComponentsInChildren<Collider2D>();
            audioSource = RagDoll.Core.WorldSfx.Create(gameObject);
        }

        private void Start()
        {
            nextFireTime = Time.time + initialDelay;
        }

        private void Update()
        {
            if (Time.time < nextFireTime) return;

            if (usePattern)
            {
                FirePatternStep();
                return;
            }

            Fire();
            nextFireTime = Time.time + Random.Range(minInterval, maxInterval);
        }

        // Una aguja por paso, en una posicion fija de la zona de salida (1 a la izquierda ... N a la derecha).
        private void FirePatternStep()
        {
            if (projectilePrefab == null) return;

            // El sonido suena una vez por pasada, no por aguja.
            if (patternIndex == 0 && fireSound != null) audioSource.PlayOneShot(fireSound, soundVolume);

            float t = patternCount > 1 ? patternIndex / (float)(patternCount - 1) : 0.5f;
            Vector2 local = spawnOffset + new Vector2(
                Mathf.Lerp(-spawnSize.x * 0.5f, spawnSize.x * 0.5f, t),
                Random.Range(-spawnSize.y * 0.5f, spawnSize.y * 0.5f));
            SpawnProjectile(local);

            patternIndex++;
            if (patternIndex >= patternCount)
            {
                patternIndex = 0;
                nextFireTime = Time.time + patternRestartDelay;
            }
            else
            {
                nextFireTime = Time.time + patternStepDelay;
            }
        }

        private void Fire()
        {
            if (projectilePrefab == null) return;

            int count = Random.Range(minProjectiles, maxProjectiles + 1);
            if (count > 0 && fireSound != null) audioSource.PlayOneShot(fireSound, soundVolume);

            for (int i = 0; i < count; i++)
            {
                Vector2 local = spawnOffset + new Vector2(
                    Random.Range(-spawnSize.x * 0.5f, spawnSize.x * 0.5f),
                    Random.Range(-spawnSize.y * 0.5f, spawnSize.y * 0.5f));
                SpawnProjectile(local);
            }
        }

        private void SpawnProjectile(Vector2 local)
        {
            Transform origin = Origin;
            Vector3 position = origin.position + origin.rotation * (Vector3)local;

            float angle = Random.Range(-spreadAngle, spreadAngle);
            Vector2 direction = Quaternion.Euler(0f, 0f, angle) * origin.up;

            float speed = launchSpeed + Random.Range(-speedVariance, speedVariance);

            RainProjectile projectile = Instantiate(projectilePrefab, position, Quaternion.identity);
            projectile.Launch(direction.normalized * speed, ownColliders);
        }

        private void OnDrawGizmosSelected()
        {
            Transform origin = Origin;
            Gizmos.color = Color.cyan;

            Gizmos.matrix = Matrix4x4.TRS(origin.position, origin.rotation, Vector3.one);
            Gizmos.DrawWireCube(spawnOffset, spawnSize);
            Gizmos.DrawRay(spawnOffset, Vector3.up * 1.5f);
        }
    }
}