using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ─────────────────────────────────────────────────────────────────────────────
// O "cerebro" do jogo: liga a escolha de avatar, a Academia (portas/fases) e o
// editor de automatos. Controla a progressao, o XP e a validacao de cada fase.
//
// Fluxo: escolher avatar -> Academia (mentor explica a porta) -> editor ->
//        construir o AFD -> Validar -> porta abre + XP -> proxima porta -> ...
// ─────────────────────────────────────────────────────────────────────────────
public class GameFlowController : MonoBehaviour
{
    [Header("Telas")]
    [SerializeField] private GameObject academyPanel;        // tela da Academia (porta)
    [SerializeField] private GameObject[] gameplayPanels;    // Toolbar, Workspace, FeedbackPanel
    [SerializeField] private GameObject victoryPanel;        // tela de vitoria (opcional)

    [Header("Academia / Mentor")]
    [SerializeField] private TMP_Text mentorText;            // balao de fala do avatar
    [SerializeField] private TMP_Text portalText;            // "Porta 1 · A Porta do Sufixo"
    [SerializeField] private TMP_Text playerAvatarText;      // nome do avatar escolhido
    [SerializeField] private Image playerAvatarImage;        // imagem do mentor (avatar escolhido)

    [Header("Sprites dos avatares (arraste os 4 da pasta Art)")]
    [SerializeField] private Sprite estudanteSprite;
    [SerializeField] private Sprite pesquisadorSprite;
    [SerializeField] private Sprite roboSprite;
    [SerializeField] private Sprite mestreSprite;

    [Header("Editor")]
    [SerializeField] private AutomataBuilderController builder; // construtor visual de AFD
    [SerializeField] private Button validateButton;          // botao "Validar Fase"
    [SerializeField] private TMP_Text feedbackText;          // mesmo ResultText do editor

    [Header("Progresso")]
    [SerializeField] private TMP_Text xpText;                // mostra XP e porta atual

    // Estado do jogo durante a partida.
    private List<PhaseDefinition> phases;
    private int currentPhaseIndex;
    private int totalXP;
    private string avatarName = "Aprendiz";
    private bool justCompletedPhase;

    private PhaseDefinition Current
    {
        get { return phases[currentPhaseIndex]; }
    }

    private void Awake()
    {
        // Carrego as 4 fases definidas no PhaseDatabase.
        phases = PhaseDatabase.CreatePhases();
    }

    private void Start()
    {
        if (validateButton != null)
        {
            validateButton.onClick.AddListener(ValidatePhase);
        }

        if (victoryPanel != null)
        {
            victoryPanel.SetActive(false);
        }
    }

    // Chamado pelo AvatarSelectionController quando o jogador clica "Comecar".
    public void BeginGame(string avatar)
    {
        avatarName = avatar;
        currentPhaseIndex = 0;
        totalXP = 0;
        justCompletedPhase = false;
        ShowAcademyForCurrentPhase();
    }

    // Mostra a Academia com o mentor explicando a porta/fase atual.
    private void ShowAcademyForCurrentPhase()
    {
        if (academyPanel != null)
        {
            academyPanel.SetActive(true);
        }
        SetGameplayVisible(false);

        if (victoryPanel != null)
        {
            victoryPanel.SetActive(false);
        }

        PhaseDefinition p = Current;

        if (playerAvatarText != null)
        {
            playerAvatarText.text = avatarName;
        }

        // Mostra a imagem do avatar escolhido como mentor (e tira o azul do placeholder).
        if (playerAvatarImage != null)
        {
            Sprite avatarSprite = SpriteForAvatar(avatarName);
            if (avatarSprite != null)
            {
                playerAvatarImage.sprite = avatarSprite;
                playerAvatarImage.color = Color.white;
                playerAvatarImage.preserveAspect = true;
            }
        }

        if (portalText != null)
        {
            portalText.text = "Porta " + p.Number + " · " + p.Title;
        }

        if (mentorText != null)
        {
            // O avatar "fala" as instrucoes como um mentor.
            string intro = justCompletedPhase
                ? "Mandou bem! A porta abriu. Proximo desafio:\n\n"
                : "";
            mentorText.text = avatarName + ": " + intro + p.MentorBriefing +
                              "\n\n" + ExamplesLine(p) +
                              "\n\nDica: " + p.Hint;
        }

        UpdateXP();
        justCompletedPhase = false;
    }

    // Devolve o sprite do avatar escolhido (mesmos nomes usados no AvatarSelectionController).
    private Sprite SpriteForAvatar(string name)
    {
        switch (name)
        {
            case "Estudante": return estudanteSprite;
            case "Pesquisador": return pesquisadorSprite;
            case "Robo": return roboSprite;
            case "Mestre": return mestreSprite;
            default: return estudanteSprite;
        }
    }

    // Chamado pelo AcademyPortalController quando o jogador entra na porta.
    // Configura o editor para a fase atual.
    public void OnEditorOpened()
    {
        // Jogo ja concluido: nao ha mais fase para abrir.
        if (currentPhaseIndex >= phases.Count)
        {
            return;
        }

        PhaseDefinition p = Current;

        if (builder != null)
        {
            // Comeca cada porta com o workspace limpo.
            builder.ResetForNewPhase();
            builder.SetAlphabet(p.Alphabet);
            // Alfabeto na 1a linha (curta) para sempre aparecer; objetivo na 2a.
            builder.SetObjectiveText(
                "FASE " + p.Number + " · " + p.Title + "     |     Alfabeto: " + string.Join("  ", p.Alphabet) + "\n" +
                p.Objective);
        }

        if (feedbackText != null)
        {
            feedbackText.text = "Monte o automato e clique em Validar Fase.";
            feedbackText.color = new Color(0.78f, 0.90f, 0.96f);
        }
    }

    // Roda TODOS os casos de teste da fase no automato que o jogador montou.
    private void ValidatePhase()
    {
        if (builder == null)
        {
            return;
        }

        Automaton automaton = builder.CurrentAutomaton;
        PhaseDefinition p = Current;

        int passed = 0;
        PhaseTestCase firstFailure = null;
        bool failureWasAccepted = false;

        foreach (PhaseTestCase test in p.TestCases)
        {
            SimulationResult result = automaton.Simulate(test.Word);

            if (result == null)
            {
                ShowFeedback("Defina um estado inicial. Crie um estado: o primeiro vira inicial automaticamente.", false);
                return;
            }

            bool correct = result.Accepted == test.ShouldAccept;
            if (correct)
            {
                passed++;
            }
            else if (firstFailure == null)
            {
                firstFailure = test;
                failureWasAccepted = result.Accepted;
            }
        }

        if (firstFailure == null)
        {
            // Passou em todos: fase concluida!
            PhaseComplete();
        }
        else
        {
            // Feedback pedagogico: mostra um caso que ainda esta errado.
            string word = string.IsNullOrEmpty(firstFailure.Word) ? "(vazia)" : firstFailure.Word;
            string deveria = firstFailure.ShouldAccept ? "ACEITAR" : "REJEITAR";
            string fez = failureWasAccepted ? "aceitou" : "rejeitou";
            ShowFeedback(
                "Ainda nao! (" + passed + "/" + p.TestCases.Count + " testes ok)\n" +
                "A palavra \"" + word + "\" deveria " + deveria + ", mas seu automato " + fez + ".\n" +
                "Revise as transicoes e os estados finais.", false);
        }
    }

    // Conclui a fase: ganha XP, avanca ou mostra vitoria.
    private void PhaseComplete()
    {
        totalXP += Current.RewardXP;
        UpdateXP();

        ShowFeedback("AUTOMATO CORRETO! Porta aberta! +" + Current.RewardXP + " XP", true);

        currentPhaseIndex++;
        justCompletedPhase = true;

        if (currentPhaseIndex >= phases.Count)
        {
            // Acabaram as fases: vitoria.
            StartCoroutine(GoToVictoryAfterDelay());
        }
        else
        {
            // Volta para a Academia mostrando a proxima porta.
            StartCoroutine(GoToAcademyAfterDelay());
        }
    }

    private IEnumerator GoToAcademyAfterDelay()
    {
        yield return new WaitForSeconds(1.8f);
        ShowAcademyForCurrentPhase();
    }

    private IEnumerator GoToVictoryAfterDelay()
    {
        yield return new WaitForSeconds(1.8f);

        SetGameplayVisible(false);

        if (victoryPanel != null)
        {
            // Se houver um painel de vitoria dedicado, mostra ele.
            if (academyPanel != null)
            {
                academyPanel.SetActive(false);
            }
            victoryPanel.SetActive(true);
        }
        else if (academyPanel != null)
        {
            // Sem painel dedicado: mostro a vitoria na propria Academia.
            academyPanel.SetActive(true);
            if (portalText != null)
            {
                portalText.text = "TODAS AS PORTAS ABERTAS!";
            }
        }

        if (mentorText != null)
        {
            mentorText.text = avatarName + ": Parabens! Voce dominou os automatos e abriu todas as portas da Academia!\n\nXP total: " + totalXP + ".";
        }

        if (xpText != null)
        {
            xpText.text = "XP: " + totalXP + "    COMPLETO!";
        }
    }

    private void UpdateXP()
    {
        if (xpText != null)
        {
            int doorNumber = Mathf.Min(currentPhaseIndex + 1, phases.Count);
            xpText.text = "XP: " + totalXP + "    Porta " + doorNumber + "/" + phases.Count;
        }
    }

    private void ShowFeedback(string message, bool success)
    {
        if (feedbackText != null)
        {
            feedbackText.text = message;
            feedbackText.color = success
                ? new Color(0.06f, 0.72f, 0.51f)   // verde
                : new Color(0.94f, 0.27f, 0.27f);  // vermelho
        }

        Debug.Log(message);
    }

    // Monta uma linha de exemplos a partir dos casos de teste (ate 3 de cada).
    private string ExamplesLine(PhaseDefinition p)
    {
        List<string> accepts = new List<string>();
        List<string> rejects = new List<string>();

        foreach (PhaseTestCase test in p.TestCases)
        {
            string word = string.IsNullOrEmpty(test.Word) ? "(vazia)" : test.Word;
            if (test.ShouldAccept && accepts.Count < 3)
            {
                accepts.Add(word);
            }
            else if (!test.ShouldAccept && rejects.Count < 3)
            {
                rejects.Add(word);
            }
        }

        return "Aceita: " + string.Join(", ", accepts) + "    Rejeita: " + string.Join(", ", rejects);
    }

    private void SetGameplayVisible(bool visible)
    {
        if (gameplayPanels == null)
        {
            return;
        }

        foreach (GameObject panel in gameplayPanels)
        {
            if (panel != null)
            {
                panel.SetActive(visible);
            }
        }
    }
}
