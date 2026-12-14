using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class StationUI : MonoBehaviour
{
    [SerializeField] CakeBuilder cake;

    [Header("Paneles")]
    [SerializeField] GameObject layersPanel;
    [SerializeField] GameObject piecesPanel;
    [SerializeField] GameObject toppingPanel;
    [SerializeField] GameObject deliverPanel;

    [Header("Estación de capas")]
    [SerializeField] Button bigButton;
    [SerializeField] Button smallButton;
    [SerializeField] Button removeButton;
    [SerializeField] TMP_Text layersInfo;

    [Header("Botones generados")]
    [SerializeField] Button optionButtonPrefab;  // botón con un hijo Image llamado "Icon"
    [SerializeField] Transform piecesContainer;  // dentro de PiecesPanel
    [SerializeField] Transform toppingsContainer; // dentro de ToppingPanel

    int builtPiecesSize = -2;
    int builtToppingsSize = -2;

    void Update()
    {
        StationType type;
        bool active = StationController.Instance.TryGetActiveStation(out type)
                      && !CustomerManager.Instance.GameOver    // con la pantalla final no se muestran
                      && !StationController.Instance.IsPacking; // ni mientras se empaqueta el pastel

        layersPanel.SetActive(active && type == StationType.Layers);
        piecesPanel.SetActive(active && type == StationType.Colors);
        toppingPanel.SetActive(active && type == StationType.Topping);
        deliverPanel.SetActive(active && type == StationType.Deliver);

        if (!active) return;

        if (type == StationType.Layers) RefreshLayers();
        if (type == StationType.Colors) BuildPieces();
        if (type == StationType.Topping) BuildToppings();
    }

    void RefreshLayers()
    {
        int locked = cake.LockedSize; // -1 = pastel vacío
        bool full = cake.IsFull;
        bool busy = cake.IsBusy;

        bigButton.interactable = !full && !busy && (locked == -1 || locked == 0);
        smallButton.interactable = !full && !busy && (locked == -1 || locked == 1);
        removeButton.interactable = cake.LayerCount > 0;

        if (layersInfo != null)
            layersInfo.text = "Capas: " + cake.LayerCount + "/" + cake.MaxLayers;
    }

    void BuildPieces()
    {
        int size = cake.LockedSize;
        if (size == builtPiecesSize) return; // ya están hechos para este tamaño
        builtPiecesSize = size;

        Clear(piecesContainer);
        if (size < 0) return;

        PieceOption[] pieces = cake.GetSet(size).pieces;
        for (int i = 0; i < pieces.Length; i++)
        {
            int index = i; // copia, para que cada botón recuerde su número
            Button b = CreateButton(piecesContainer, pieces[i].icon);
            b.onClick.AddListener(() => StationController.Instance.SetPiece(index));
        }
    }

    void BuildToppings()
    {
        int size = cake.LockedSize;
        if (size == builtToppingsSize) return;
        builtToppingsSize = size;

        Clear(toppingsContainer);
        if (size < 0) return;

        ToppingOption[] toppings = cake.GetSet(size).toppings;
        int unlocked = CustomerManager.Instance.ToppingsUnlockedFor(size);
        Sprite lockSprite = Resources.Load<Sprite>("Fx/lock");
        for (int i = 0; i < toppings.Length; i++)
        {
            int index = i;
            Button b = CreateButton(toppingsContainer, toppings[i].icon);
            if (i < unlocked)
            {
                b.onClick.AddListener(() => StationController.Instance.SetTopping(index));
                continue;
            }

            // Bloqueado: gris, con candado y sin poder pulsarse (se desbloquea juntando estrellas)
            b.interactable = false;
            Transform iconT = b.transform.Find("Icon");
            if (iconT != null) iconT.GetComponent<Image>().color = new Color(0.4f, 0.4f, 0.4f, 0.5f);
            if (lockSprite != null)
            {
                GameObject l = new GameObject("Candado", typeof(RectTransform));
                l.transform.SetParent(b.transform, false);
                RectTransform lr = (RectTransform)l.transform;
                lr.anchorMin = lr.anchorMax = lr.pivot = new Vector2(1f, 0f);
                lr.anchoredPosition = new Vector2(-4f, 4f);
                lr.sizeDelta = new Vector2(40f, 40f);
                Image li = l.AddComponent<Image>();
                li.sprite = lockSprite;
                li.preserveAspect = true;
                li.raycastTarget = false;
            }
        }
    }

    Button CreateButton(Transform parent, Sprite icon)
    {
        Button b = Instantiate(optionButtonPrefab, parent);
        Transform iconT = b.transform.Find("Icon");
        Image img = iconT != null ? iconT.GetComponent<Image>() : b.image;
        img.sprite = icon;
        return b;
    }

    static void Clear(Transform container)
    {
        foreach (Transform child in container)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }
}