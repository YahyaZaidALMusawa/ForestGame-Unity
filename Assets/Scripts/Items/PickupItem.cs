using ForestGame.Combat;
using ForestGame.Managers;
using ForestGame.Player;
using UnityEngine;

namespace ForestGame.Items
{
    public class PickupItem : MonoBehaviour
    {
        public AidItemType itemType = AidItemType.Apple;
        public int amount = 1;
        public bool startHiddenInsideCrate = false;

        [Header("Animation & Glow")]
        public float bobAmplitude = 0.24f;
        public float bobSpeed = 2.6f;
        public float rotateSpeed = 80f;
        public Transform haloVisual;

        private Vector3 _basePosition;
        private bool _collected;

        private void Awake()
        {
            _basePosition = transform.position;
        }

        private void Start()
        {
            _basePosition = transform.position;
            if (startHiddenInsideCrate)
            {
                gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (_collected) return;

            float offsetY = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            transform.position = _basePosition + Vector3.up * offsetY;
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);

            if (haloVisual != null)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 4f) * 0.15f;
                haloVisual.localScale = new Vector3(1.5f * pulse, 0.04f, 1.5f * pulse);
                haloVisual.Rotate(Vector3.up, -120f * Time.deltaTime, Space.Self);
            }
        }

        public void RevealFromCrate()
        {
            _collected = false;
            _basePosition = transform.position;
            gameObject.SetActive(true);
            VfxFactory.SpawnBurst(transform.position, AidItemData.GetColor(itemType), 12, 4f, 0.22f, 0.45f);
        }

        public void ResetItem()
        {
            _collected = false;
            transform.position = _basePosition;
            gameObject.SetActive(!startHiddenInsideCrate);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected) return;
            if (!other.CompareTag("Player")) return;

            PlayerStats stats = other.GetComponentInParent<PlayerStats>();
            if (stats == null) return;

            _collected = true;
            stats.AddItem(itemType, amount);
            VfxFactory.SpawnBurst(transform.position, AidItemData.GetColor(itemType), 15, 4.8f, 0.22f, 0.45f);
            FloatingDamageNumber.Spawn(transform.position + Vector3.up * 0.8f, "+1 " + AidItemData.GetShortLabel(itemType), AidItemData.GetColor(itemType), 0.9f);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.ShowBanner("Picked up " + AidItemData.GetDisplayName(itemType) + "!", AidItemData.GetColor(itemType));
            }

            gameObject.SetActive(false);
        }
    }
}
