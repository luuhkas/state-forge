using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AvatarSelectionController : MonoBehaviour
{
    // Estes campos aparecem no Inspector da Unity por causa do SerializeField.
    // Assim eu consigo ligar os botoes da cena sem precisar procurar por nome no codigo.
    [SerializeField] private Button estudanteButton;
    [SerializeField] private Button pesquisadorButton;
    [SerializeField] private Button roboButton;
    [SerializeField] private Button mestreButton;
    [SerializeField] private Button startButton;
    [SerializeField] private GameObject avatarPanel;
    [SerializeField] private GameObject academyPanel;
    [SerializeField] private TMP_Text playerAvatarText;
    [SerializeField] private GameObject[] gameplayPanels;

    // Cerebro do jogo. Quando ligado, ele assume o controle das fases.
    [SerializeField] private GameFlowController gameFlow;

    // Guardo qual botao/avatar esta selecionado para mudar o destaque visual.
    private Button selectedButton;
    private string selectedAvatar = "Estudante";

    private readonly Color normalColor = new Color(0.07f, 0.12f, 0.21f);
    private readonly Color selectedColor = new Color(0.00f, 0.47f, 0.67f);

    public string SelectedAvatar => selectedAvatar;

    private void Start()
    {
        // AddListener liga o clique do botao a uma funcao.
        // Usei lambda para passar qual avatar pertence a cada botao.
        estudanteButton.onClick.AddListener(() => SelectAvatar("Estudante", estudanteButton));
        pesquisadorButton.onClick.AddListener(() => SelectAvatar("Pesquisador", pesquisadorButton));
        roboButton.onClick.AddListener(() => SelectAvatar("Robo", roboButton));
        mestreButton.onClick.AddListener(() => SelectAvatar("Mestre", mestreButton));
        startButton.onClick.AddListener(StartGame);

        // A tela de Academia e a tela de construcao ficam escondidas enquanto o jogador escolhe o avatar.
        academyPanel.SetActive(false);
        SetGameplayVisible(false);
        SelectAvatar("Estudante", estudanteButton);
    }

    private void SelectAvatar(string avatarName, Button button)
    {
        // Atualizo os dados escolhidos e depois recalculo as cores dos quatro botoes.
        selectedAvatar = avatarName;
        selectedButton = button;

        SetButtonColor(estudanteButton, estudanteButton == selectedButton);
        SetButtonColor(pesquisadorButton, pesquisadorButton == selectedButton);
        SetButtonColor(roboButton, roboButton == selectedButton);
        SetButtonColor(mestreButton, mestreButton == selectedButton);
    }

    private void SetButtonColor(Button button, bool selected)
    {
        // O componente Image e o fundo visual do botao no Canvas.
        Image image = button.GetComponent<Image>();
        image.color = selected ? selectedColor : normalColor;

        // TMP_Text e o texto filho do botao. Ele muda de cor junto com o destaque.
        TMP_Text label = button.GetComponentInChildren<TMP_Text>();
        label.color = selected ? Color.white : new Color(0.78f, 0.90f, 0.96f);
    }

    private void StartGame()
    {
        // Quando comeca o jogo, a tela de avatar some.
        avatarPanel.SetActive(false);

        if (gameFlow != null)
        {
            // O cerebro do jogo abre a Academia com a primeira fase e o mentor.
            gameFlow.BeginGame(selectedAvatar);
        }
        else
        {
            // Comportamento antigo (caso o GameFlow ainda nao esteja ligado).
            academyPanel.SetActive(true);
            playerAvatarText.text = selectedAvatar;
        }

        Debug.Log("Avatar selecionado: " + selectedAvatar);
    }

    private void SetGameplayVisible(bool visible)
    {
        // Uso um array para esconder/mostrar Toolbar, Workspace e FeedbackPanel de uma vez.
        foreach (GameObject panel in gameplayPanels)
        {
            panel.SetActive(visible);
        }
    }
}
