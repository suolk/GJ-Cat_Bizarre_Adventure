using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Emitter : MonoBehaviour
{
    public SpriteRenderer shine;
    public SpriteRenderer signImage;
    public BoxCollider2D colli;

    [Tooltip("The one cat placed in the prefab. Copies of it are made when the game starts.")]
    public SpriteRenderer catTemplate;

    [Tooltip("Cat silhouette sprites (Curtain_Icon_*), PlayerState order: NORMAL, SOFT, HARD")]
    public Sprite[] iconSprites = new Sprite[3];

    [Tooltip("Distance between cats along the beam")]
    [Min(0.1f)]
    public float catSpacing = 2f;

    [Tooltip("Distance from either end of the beam to the nearest cat")]
    public float catMargin = 0.5f;

    [Tooltip("Beam length in units. Drives shine, cats and collider together. <= 0 keeps the collider's current height.")]
    public float length = -1f;

    public Color normalColor = Color.white;
    public Color softColor = new Color(1f, 0.27f, 0.63f);
    public Color hardColor = new Color(0.12f, 0.24f, 0.86f);

    public PlayerState curState = PlayerState.NORMAL;
    public bool isOpen = true;

    ///<summary>catTemplate plus one copy per extra cat, made once in Awake</summary>
    private readonly List<SpriteRenderer> _cats = new List<SpriteRenderer>();

    private void Awake()
    {
        BuildCats();
        ApplyLength();
        ChangeShineColor();
        shine.gameObject.SetActive(isOpen);
        colli.enabled = isOpen;
    }

    private void OnValidate()
    {
        if (shine == null || signImage == null || colli == null) return;

        // preview length / form in the editor. Only the template cat exists here,
        // the other positions are drawn by OnDrawGizmosSelected
        ApplyLength();
        ChangeShineColor();
    }

    public void SwitchEmitter()
    {
        isOpen = !isOpen;
        shine.gameObject.SetActive(isOpen);
        colli.enabled = isOpen;

        Debug.Log($"{name}'s cur state is {isOpen}");
    }

    public void ChangeEmitterType()
    {
        int nextState = ((int)curState + 1) % 3;
        curState = (PlayerState)nextState;

        // todo: change color of shine
        ChangeShineColor();

        Debug.Log($"{name}'s cur emitter type is {curState}");
    }

    private void ChangeShineColor()
    {
        switch (curState)
        {
            case PlayerState.NORMAL:
                shine.color = normalColor;
                signImage.color = normalColor;
                break;

            case PlayerState.SOFT:
                shine.color = softColor;
                signImage.color = softColor;
                break;

            case PlayerState.HARD:
                shine.color = hardColor;
                signImage.color = hardColor;
                break;
        }

        UpdateCatSprites();
    }

    private float BeamLength()
    {
        // beams placed before `length` existed keep it in the collider;
        // never write it back to `length`, or the prefab's value would leak into every instance
        return length > 0 ? length : colli.size.y;
    }

    private void ApplyLength()
    {
        float len = BeamLength();

        // the beam hangs down from the emitter, its top edge stays at local y = 0.5
        float center = 0.5f - len / 2f;
        colli.size = new Vector2(colli.size.x, len);
        colli.offset = new Vector2(colli.offset.x, center);
        Vector3 pos = shine.transform.localPosition;
        shine.transform.localPosition = new Vector3(pos.x, center, pos.z);

        if (shine.drawMode == SpriteDrawMode.Simple)
        {
            // old stretched sprite
            shine.transform.localScale = new Vector3(shine.transform.localScale.x, len, 1);
            return;
        }

        shine.transform.localScale = Vector3.one;
        shine.size = new Vector2(shine.size.x, len);
        LayoutCats(len);
    }

    private void BuildCats()
    {
        _cats.Clear();
        if (catTemplate == null) return;

        // copy the template once for every extra cat this beam needs
        int count = CatCount(BeamLength());
        _cats.Add(catTemplate);
        for (int i = 1; i < count; i++)
        {
            _cats.Add(Instantiate(catTemplate, catTemplate.transform.parent));
        }
    }

    ///<summary>How many cats fit on a beam of this length, at least one</summary>
    private int CatCount(float len)
    {
        float usable = Mathf.Max(0f, len - 2 * catMargin);
        return Mathf.FloorToInt(usable / catSpacing) + 1;
    }

    ///<summary>Position of the i-th cat in Shine space, whose top edge is at +len/2</summary>
    private Vector3 CatPosition(float len, int i)
    {
        return new Vector3(0, len / 2f - catMargin - i * catSpacing, 0);
    }

    private void LayoutCats(float len)
    {
        if (catTemplate == null) return;

        int count = CatCount(len);

        // outside play mode only the template exists
        int n = Mathf.Max(1, _cats.Count);
        for (int i = 0; i < n; i++)
        {
            SpriteRenderer cat = _cats.Count > 0 ? _cats[i] : catTemplate;

            // settings left over from the tiled icon
            cat.drawMode = SpriteDrawMode.Simple;
            cat.flipX = false;
            cat.flipY = false;

            cat.enabled = i < count;
            if (i >= count) continue;

            // follow the beam, but always stand upright in world space
            cat.transform.localPosition = CatPosition(len, i);
            cat.transform.rotation = Quaternion.identity;
        }
    }

    private void UpdateCatSprites()
    {
        int i = (int)curState;
        if (i < 0 || i >= iconSprites.Length || iconSprites[i] == null) return;

        if (catTemplate != null) catTemplate.sprite = iconSprites[i];
        foreach (var cat in _cats)
        {
            cat.sprite = iconSprites[i];
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (shine == null || colli == null || catTemplate == null) return;

        // where the copies will appear once the game runs
        float len = BeamLength();
        Gizmos.color = Color.yellow;
        for (int i = 0; i < CatCount(len); i++)
        {
            Gizmos.DrawWireCube(shine.transform.TransformPoint(CatPosition(len, i)), catTemplate.bounds.size);
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.tag == "Player")
        {
            // todo: change player state here
            collision.gameObject.GetComponentInParent<PlayerStateController>()?.SwitchStyle(curState);
        }
    }
}
