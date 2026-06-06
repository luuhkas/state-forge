using UnityEngine;
using UnityEngine.UI;

public class AcademyPortalController : MonoBehaviour
{
    // Este script controla a passagem da tela da Academia para o puzzle de automatos.
    // A porta representa a fase atual; clicar nela abre o desafio.
    [SerializeField] private Button portalButton;
    [SerializeField] private GameObject academyPanel;
    [SerializeField] private GameObject[] gameplayPanels;

    // Cerebro do jogo. Quando ligado, ele configura a fase ao abrir o editor.
    [SerializeField] private GameFlowController gameFlow;

    private void Start()
    {
        portalButton.onClick.AddListener(OpenPuzzle);
        SetGameplayVisible(false);
    }

    private void OpenPuzzle()
    {
        // Ao entrar no portal, escondo a Academia e mostro o construtor visual de AFD.
        academyPanel.SetActive(false);
        SetGameplayVisible(true);

        // Avisa o cerebro para configurar o editor com a fase atual.
        if (gameFlow != null)
        {
            gameFlow.OnEditorOpened();
        }
    }

    private void SetGameplayVisible(bool visible)
    {
        // Os paineis do puzzle sao controlados juntos: toolbar, workspace e feedback.
        foreach (GameObject panel in gameplayPanels)
        {
            panel.SetActive(visible);
        }
    }
}
