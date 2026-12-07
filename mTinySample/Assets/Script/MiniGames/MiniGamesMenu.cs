using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Mini Games: the hub with three cards (Draw, Golf, Piano). The home button
// goes back to the hub from a game, and to the title screen from the hub.
// mTiny wears the costume chosen in Customize everywhere here.
public class MiniGamesMenu : MonoBehaviour
{
    public GameObject hub;
    public GameObject[] games = new GameObject[3];        // Draw, Golf, Piano
    public string titleScene = "MainMenu";

    [Header("mTiny in its costume")]
    public MissionCatalog catalog;
    public Sprite[] costumePictures = new Sprite[CostumeRules.Count];
    public Image[] mtinyImages;

    private int open = -1;

    private void Start()
    {
        var store = new PlayerPrefsProgressStore();
        Costume c = catalog != null
            ? CostumeRules.Selected(store, new MissionProgress(catalog, store), catalog)
            : CostumeRules.SelectedRaw(store);
        Sprite picture = (int)c < costumePictures.Length ? costumePictures[(int)c] : null;
        if (picture != null)
            foreach (Image img in mtinyImages) if (img != null) img.sprite = picture;
        ShowHub();
    }

    public void Play(int game)
    {
        open = game;
        if (hub != null) hub.SetActive(false);
        for (int i = 0; i < games.Length; i++) if (games[i] != null) games[i].SetActive(i == game);
        AudioManager.Play(Sfx.Sparkle);
    }

    public void ShowHub()
    {
        open = -1;
        foreach (GameObject g in games) if (g != null) g.SetActive(false);
        if (hub != null) hub.SetActive(true);
    }

    public void Home()
    {
        if (open >= 0) ShowHub();
        else SceneManager.LoadScene(titleScene);
    }

    private void Update()
    {
        // Android back button / Escape works like the home button
        if (Input.GetKeyDown(KeyCode.Escape)) Home();
    }
}
