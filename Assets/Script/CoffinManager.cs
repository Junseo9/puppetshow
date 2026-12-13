using DG.Tweening;
using UnityEngine;

public class CoffinManager : MonoBehaviour
{
    public float Limit = 0.3f;
    public bool IsLimit = false; 
    private float delta = 0;
    public GameObject[] saenggingu;
    public AudioSource sfx;
    public AudioClip[] hitSfx;
    private int a = 0;
    private Sprite initSprite;
    private void Awake()
    {
        initSprite = GetComponent<SpriteRenderer>().sprite;
    }
    public void ResetCoffin()
    {
        a = 0;
        delta = 0;
        IsLimit = false;
        if (initSprite != null) GetComponent<SpriteRenderer>().sprite = initSprite;
    }
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (delta >= Limit && !IsLimit)
        {
            if (collision.transform.CompareTag("Player"))
            {
                float spd = Mathf.Sqrt(collision.transform.GetComponent<Rigidbody2D>().linearVelocityX * collision.transform.GetComponent<Rigidbody2D>().linearVelocityX + collision.transform.GetComponent<Rigidbody2D>().linearVelocityY * collision.transform.GetComponent<Rigidbody2D>().linearVelocityY);
                if (spd > 30 && a < saenggingu.Length)
                {
                    delta = 0;
                    gameObject.GetComponent<SpriteRenderer>().sprite = saenggingu[a].GetComponent<SpriteRenderer>().sprite;
                    transform.DOShakePosition(0.2f, 0.25f);
                    if (hitSfx != null && hitSfx.Length > 0)
                    {
                        var clip = hitSfx[a % hitSfx.Length];
                        if (clip != null)
                        {
                            if (sfx == null)
                            {
                                sfx = gameObject.GetComponent<AudioSource>();
                                if (sfx == null) sfx = gameObject.AddComponent<AudioSource>();
                                sfx.spatialBlend = 0f;
                            }
                            sfx.pitch = Random.Range(0.9f, 1.1f);
                            sfx.PlayOneShot(clip);
                        }
                    }
                    a++;
                }
                if (a == saenggingu.Length-1)
                {
                    IsLimit = true;
                }

            }
        }
    }
    // Update is called once per frame
    void Update()
    {
        delta += Time.deltaTime;
    }
}
