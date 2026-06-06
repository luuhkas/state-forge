using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AutomataBuilderController : MonoBehaviour
{
    // Enum e uma forma simples de representar uma lista fixa de opcoes.
    // Aqui ele guarda qual ferramenta da toolbar esta ativa no momento.
    private enum BuilderTool
    {
        Select,
        State,
        Transition,
        Delete
    }

    // Liga a parte VISUAL (linha + rotulo na tela) com a parte LOGICA (o modelo
    // AutomatonTransition usado na simulacao). Assim, ao apagar um estado, eu
    // removo tanto o desenho quanto a transicao do modelo.
    private class TransitionVisual
    {
        public RectTransform FromState { get; }
        public RectTransform ToState { get; }
        public GameObject Container { get; }        // agrupa os segmentos da curva + a seta
        public RectTransform[] Segments { get; }    // pedacos finos que, juntos, formam a curva
        public RectTransform[] Barbs { get; }       // as duas "farpas" da ponta da seta
        public GameObject LabelObject { get; }
        public AutomatonTransition Model { get; }

        public TransitionVisual(RectTransform fromState, RectTransform toState, GameObject container, RectTransform[] segments, RectTransform[] barbs, GameObject labelObject, AutomatonTransition model)
        {
            FromState = fromState;
            ToState = toState;
            Container = container;
            Segments = segments;
            Barbs = barbs;
            LabelObject = labelObject;
            Model = model;
        }
    }

    // Referencias preenchidas no Inspector. Cada botao da toolbar chama uma acao.
    [SerializeField] private Button selectButton;
    [SerializeField] private Button stateButton;
    [SerializeField] private Button transitionButton;
    [SerializeField] private Button deleteButton;
    [SerializeField] private Button resetButton;

    // RectTransform e usado em elementos de UI. O workspace e a area onde o automato e montado.
    [SerializeField] private RectTransform workspace;

    // Campos NOVOS do passo 2 (a parte de teste/simulacao).
    // Ligue-os no Inspector; enquanto estiverem vazios, o codigo apenas ignora.
    [SerializeField] private TMP_InputField testInputField; // onde o jogador digita a palavra
    [SerializeField] private Button testButton;             // botao "Testar"
    [SerializeField] private TMP_Text resultText;           // mostra ACEITA / REJEITA e o caminho
    [SerializeField] private TMP_Text objectiveText;        // objetivo da fase fixo no topo (passo 3)

    // Cores principais do editor, seguindo a identidade visual escura/ciano do jogo.
    private readonly Color normalButtonColor = new Color(0.07f, 0.12f, 0.21f);
    private readonly Color activeButtonColor = new Color(0.00f, 0.47f, 0.67f);
    private readonly Color resetButtonColor = new Color(0.35f, 0.08f, 0.10f);
    private readonly Color stateColor = new Color(0.03f, 0.55f, 0.75f);
    private readonly Color acceptColor = new Color(0.06f, 0.72f, 0.51f);   // verde dos finais
    private readonly Color startColor = new Color(0.96f, 0.62f, 0.04f);    // amarelo do inicial
    private readonly Color successColor = new Color(0.06f, 0.72f, 0.51f);
    private readonly Color errorColor = new Color(0.94f, 0.27f, 0.27f);

    // Variaveis de controle do editor durante o jogo.
    private BuilderTool currentTool = BuilderTool.Select;
    private Sprite stateSprite;
    private RectTransform draggedState;
    private RectTransform transitionStartState;
    private string currentTransitionSymbol = "a";
    private string[] alphabet = { "a", "b" };               // simbolos validos (muda por fase)
    private readonly List<TransitionVisual> createdTransitions = new List<TransitionVisual>();
    private Vector2 dragOffset;
    private int stateCount;
    private bool didDrag;

    // ── Aparencia das transicoes (curvas + setas), inspirado no projeto de referencia. ──
    private const int CurveSegments = 14;        // em quantos pedacos a curva e desenhada
    private const float LineThickness = 5f;      // espessura da linha
    private const float StateRadius = 32f;       // raio do circulo do estado (sizeDelta 64 -> raio 32)
    private const float EndGap = 42f;            // a linha para antes do destino (raio + folga p/ a seta)
    private const float ArrowLen = 16f;          // tamanho de cada farpa da seta
    private const float ArrowAngle = 28f;        // abertura da seta, em graus
    private readonly Color lineColor = new Color(0f, 0.78f, 1f); // ciano #00c8ff

    // ─── Parte LOGICA ────────────────────────────────────────────────────────
    // O modelo do automato e o mapa que liga cada circulo (RectTransform) ao seu
    // estado logico. Tudo que o jogador desenha tambem vive aqui, pronto para a
    // simulacao.
    private readonly Automaton automaton = new Automaton();
    private readonly Dictionary<RectTransform, AutomatonState> stateModels = new Dictionary<RectTransform, AutomatonState>();

    // Deteccao de duplo-clique para alternar estado final.
    private RectTransform lastClickedState;
    private float lastClickTime;
    private const float DoubleClickThreshold = 0.30f;

    private void Start()
    {
        // Crio um sprite circular por codigo para nao depender de imagem externa nesta fase.
        stateSprite = CreateCircleSprite(96, Color.white);

        // Cada botao troca a ferramenta ativa. Reset e uma acao separada.
        selectButton.onClick.AddListener(() => SetTool(BuilderTool.Select));
        stateButton.onClick.AddListener(() => SetTool(BuilderTool.State));
        transitionButton.onClick.AddListener(SelectOrToggleTransitionTool);
        deleteButton.onClick.AddListener(() => SetTool(BuilderTool.Delete));
        resetButton.onClick.AddListener(ResetAutomaton);

        // Botao de teste (campo novo). So liga se foi preenchido no Inspector.
        if (testButton != null)
        {
            testButton.onClick.AddListener(TestTypedWord);
        }

        if (testInputField != null)
        {
            // Apertar Enter no campo tambem testa a palavra.
            testInputField.onSubmit.AddListener(_ => TestTypedWord());
        }

        SetTransitionSymbol(alphabet[0]);
        SetTool(BuilderTool.Select);
    }

    private void Update()
    {
        HandleTransitionSymbolInput();

        // Update roda a cada frame. A acao depende da ferramenta ativa.
        if (currentTool == BuilderTool.Select)
        {
            HandleStateDragging();
            return;
        }

        if (currentTool == BuilderTool.Delete)
        {
            HandleStateDelete();
            return;
        }

        if (currentTool == BuilderTool.Transition)
        {
            HandleTransitionCreation();
            return;
        }

        // No modo State, um clique dentro do Workspace cria um novo estado.
        if (currentTool != BuilderTool.State || !Input.GetMouseButtonDown(0))
        {
            return;
        }

        if (!TryGetWorkspacePoint(out Vector2 localPoint))
        {
            return;
        }

        CreateState(localPoint);
    }

    private void HandleStateDragging()
    {
        // No primeiro clique, tento descobrir se o mouse esta em cima de algum estado.
        if (Input.GetMouseButtonDown(0))
        {
            draggedState = FindStateAtMouse();
            didDrag = false;

            if (draggedState != null && TryGetWorkspacePoint(out Vector2 localPoint))
            {
                // O offset evita que o estado pule para o centro do mouse ao comecar a arrastar.
                dragOffset = draggedState.anchoredPosition - localPoint;
            }
        }

        // Enquanto o botao do mouse estiver pressionado, atualizo a posicao do estado.
        if (Input.GetMouseButton(0) && draggedState != null && TryGetWorkspacePoint(out Vector2 currentPoint))
        {
            Vector2 newPos = currentPoint + dragOffset;
            if ((newPos - draggedState.anchoredPosition).sqrMagnitude > 4f)
            {
                didDrag = true;
            }
            draggedState.anchoredPosition = newPos;
            RefreshTransitionsFor(draggedState); // as linhas acompanham o estado arrastado
        }

        // Quando solta o mouse: se quase nao arrastou, trato como clique (duplo-clique = final).
        if (Input.GetMouseButtonUp(0))
        {
            if (draggedState != null && !didDrag)
            {
                HandleStateClickSelect(draggedState);
            }
            draggedState = null;
        }
    }

    // Clique simples em Select: detecta duplo-clique para alternar estado final.
    private void HandleStateClickSelect(RectTransform state)
    {
        bool isDoubleClick = state == lastClickedState && (Time.unscaledTime - lastClickTime) < DoubleClickThreshold;
        lastClickedState = state;
        lastClickTime = Time.unscaledTime;

        if (isDoubleClick)
        {
            ToggleAcceptState(state);
        }
    }

    private void HandleStateDelete()
    {
        // No modo Delete, um clique em cima de um estado remove aquele estado.
        if (!Input.GetMouseButtonDown(0))
        {
            return;
        }

        RectTransform selectedState = FindStateAtMouse();
        if (selectedState != null)
        {
            DeleteState(selectedState);
        }
    }

    private void HandleTransitionCreation()
    {
        // A transicao usa dois cliques: primeiro a origem, depois o destino.
        if (!Input.GetMouseButtonDown(0))
        {
            return;
        }

        RectTransform clickedState = FindStateAtMouse();
        if (clickedState == null)
        {
            // Se clicar fora de um estado, cancelo a transicao que estava comecada.
            transitionStartState = null;
            return;
        }

        if (transitionStartState == null)
        {
            // Primeiro clique: guardo de onde a transicao vai sair.
            transitionStartState = clickedState;
            return;
        }

        // Segundo clique: crio a linha usando o simbolo escolhido no momento.
        CreateTransition(transitionStartState, clickedState, currentTransitionSymbol);
        transitionStartState = null;
    }

    private void HandleTransitionSymbolInput()
    {
        // Se o jogador estiver digitando no campo de teste, nao capturo teclas aqui.
        if (testInputField != null && testInputField.isFocused)
        {
            return;
        }

        // O jogador troca o simbolo da proxima transicao pelo teclado.
        // Funciona para o alfabeto atual da fase (a/b ou 0/1).
        foreach (string symbol in alphabet)
        {
            if (Input.GetKeyDown(symbol))
            {
                SetTransitionSymbol(symbol);
            }
        }
    }

    private void SelectOrToggleTransitionTool()
    {
        // Se ainda nao estou no modo Transition, o clique apenas ativa essa ferramenta.
        if (currentTool != BuilderTool.Transition)
        {
            SetTool(BuilderTool.Transition);
            return;
        }

        // Se ja estou no modo Transition, o clique cicla para o proximo simbolo do alfabeto.
        int index = System.Array.IndexOf(alphabet, currentTransitionSymbol);
        int nextIndex = (index + 1) % alphabet.Length;
        SetTransitionSymbol(alphabet[nextIndex]);
    }

    private void SetTransitionSymbol(string symbol)
    {
        currentTransitionSymbol = symbol;

        // Atualizo o texto do botao para o jogador saber qual simbolo sera usado.
        TMP_Text transitionLabel = transitionButton.GetComponentInChildren<TMP_Text>();
        if (transitionLabel != null)
        {
            transitionLabel.text = "Transition " + currentTransitionSymbol;
        }
    }

    private bool TryGetWorkspacePoint(out Vector2 localPoint)
    {
        // Converte a posicao do mouse na tela para coordenadas locais do Workspace.
        // Isso e necessario porque UI usa RectTransform em vez de coordenadas do mundo 2D.
        Canvas canvas = workspace.GetComponentInParent<Canvas>();
        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

        bool isInside = RectTransformUtility.RectangleContainsScreenPoint(workspace, Input.mousePosition, uiCamera);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(workspace, Input.mousePosition, uiCamera, out localPoint);

        return isInside;
    }

    private void CreateState(Vector2 localPoint)
    {
        // Crio um GameObject de UI para representar o estado do automato.
        string label = "q" + stateCount;
        GameObject stateObject = new GameObject("State_" + label, typeof(RectTransform), typeof(Image));
        stateObject.transform.SetParent(workspace, false);

        // O RectTransform controla tamanho e posicao no Canvas.
        RectTransform rectTransform = stateObject.GetComponent<RectTransform>();
        rectTransform.sizeDelta = new Vector2(64f, 64f);
        rectTransform.anchoredPosition = localPoint;

        // A imagem usa o sprite circular criado no Start.
        Image image = stateObject.GetComponent<Image>();
        image.sprite = stateSprite;
        image.color = stateColor;

        // Crio um texto filho para mostrar q0, q1, q2...
        GameObject labelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(stateObject.transform, false);

        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        TextMeshProUGUI label3 = labelObject.GetComponent<TextMeshProUGUI>();
        label3.text = label;
        label3.fontSize = 24f;
        label3.alignment = TextAlignmentOptions.Center;
        label3.color = Color.white;

        // ── Parte logica: crio o estado no modelo do automato. ──
        bool isFirst = automaton.States.Count == 0;
        AutomatonState model = new AutomatonState { Label = label, IsStart = isFirst, IsAccept = false };
        automaton.States.Add(model);
        stateModels[rectTransform] = model;

        // O primeiro estado vira inicial automaticamente (ganha a seta amarela).
        if (isFirst)
        {
            UpdateStartArrow(rectTransform, true);
        }

        // Incremento para o proximo estado receber o proximo nome.
        stateCount++;
    }

    private void CreateTransition(RectTransform fromState, RectTransform toState, string symbol)
    {
        AutomatonState fromModel = GetModel(fromState);
        AutomatonState toModel = GetModel(toState);
        if (fromModel == null || toModel == null)
        {
            return;
        }

        // A transicao e desenhada como uma CURVA (varios segmentos finos) + uma SETA,
        // tudo agrupado dentro de um container para facilitar mover/apagar de uma vez.
        GameObject container = new GameObject("Transition_" + fromState.name + "_to_" + toState.name, typeof(RectTransform));
        container.transform.SetParent(workspace, false);
        RectTransform containerRect = container.GetComponent<RectTransform>();
        containerRect.anchoredPosition = Vector2.zero;
        containerRect.sizeDelta = Vector2.zero;

        // Coloco a transicao atras dos estados, para os circulos continuarem visiveis por cima.
        container.transform.SetSiblingIndex(0);

        // Os pedacinhos da curva e as duas farpas da seta.
        RectTransform[] segments = new RectTransform[CurveSegments];
        for (int i = 0; i < CurveSegments; i++)
        {
            segments[i] = CreateLineImage(container.transform);
        }
        RectTransform[] barbs = { CreateLineImage(container.transform), CreateLineImage(container.transform) };

        // Texto do simbolo da transicao.
        GameObject labelObject = new GameObject("Symbol", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(workspace, false);

        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.sizeDelta = new Vector2(42f, 30f);

        TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
        label.text = symbol;
        label.fontSize = 22f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;

        // ── Parte logica: registro a transicao no modelo. ──
        AutomatonTransition model = new AutomatonTransition { From = fromModel.Label, To = toModel.Label, Symbol = symbol };
        automaton.Transitions.Add(model);

        var visual = new TransitionVisual(fromState, toState, container, segments, barbs, labelObject, model);
        createdTransitions.Add(visual);

        // Uma transicao nova pode mudar a curvatura de outra (ex.: a inversa passa a
        // existir, entao as duas precisam se curvar). Por isso atualizo TODAS.
        UpdateAllTransitions();
    }

    // Recalcula a curva, a seta e o rotulo de UMA transicao.
    private void UpdateTransitionVisual(TransitionVisual transition)
    {
        Vector2 fromPos = transition.FromState.anchoredPosition;
        Vector2 toPos = transition.ToState.anchoredPosition;
        Vector2[] pts = new Vector2[CurveSegments + 1];
        Vector2 labelPos;

        if (transition.FromState == transition.ToState)
        {
            // Self-loop: um laco desenhado ACIMA do estado (Bezier cubica).
            float cx = fromPos.x;
            float cy = fromPos.y;
            Vector2 p0 = new Vector2(cx - 16f, cy + StateRadius);
            Vector2 c1 = new Vector2(cx - 55f, cy + StateRadius + 110f);
            Vector2 c2 = new Vector2(cx + 55f, cy + StateRadius + 110f);
            Vector2 p1 = new Vector2(cx + 16f, cy + StateRadius);
            for (int i = 0; i <= CurveSegments; i++)
            {
                pts[i] = CubicBezier(p0, c1, c2, p1, i / (float)CurveSegments);
            }
            labelPos = new Vector2(cx, cy + StateRadius + 110f + 18f);
        }
        else
        {
            // Transicao normal: Bezier quadratica, curvada conforme vizinhas (inversa/paralelas).
            Vector2 dir = (toPos - fromPos).normalized;
            Vector2 perp = new Vector2(-dir.y, dir.x);
            float curvature = ComputeCurvature(transition);
            Vector2 start = fromPos + dir * StateRadius;          // sai da BORDA do circulo
            Vector2 end = toPos - dir * EndGap;                   // para antes do destino (espaco p/ seta)
            Vector2 ctrl = (start + end) / 2f + perp * curvature; // ponto de controle deslocado
            for (int i = 0; i <= CurveSegments; i++)
            {
                pts[i] = QuadBezier(start, ctrl, end, i / (float)CurveSegments);
            }
            Vector2 mid = pts[CurveSegments / 2];
            labelPos = Mathf.Abs(curvature) > 0.1f
                ? mid + perp * Mathf.Sign(curvature) * 16f
                : mid + new Vector2(0f, 18f);
        }

        // Desenha a curva como varios segmentos finos.
        for (int i = 0; i < CurveSegments; i++)
        {
            PlaceSegment(transition.Segments[i], pts[i], pts[i + 1], LineThickness);
        }

        // Ponta da seta (um "V") no fim da curva, apontando para o estado de destino.
        Vector2 tip = pts[CurveSegments];
        Vector2 tipDir = pts[CurveSegments] - pts[CurveSegments - 1];
        float backAngle = Mathf.Atan2(tipDir.y, tipDir.x) * Mathf.Rad2Deg + 180f;
        PlaceBarb(transition.Barbs[0], tip, backAngle - ArrowAngle);
        PlaceBarb(transition.Barbs[1], tip, backAngle + ArrowAngle);

        transition.LabelObject.GetComponent<RectTransform>().anchoredPosition = labelPos;
    }

    // Atualiza o desenho de todas as transicoes (usado quando a curvatura pode mudar).
    private void UpdateAllTransitions()
    {
        foreach (TransitionVisual transition in createdTransitions)
        {
            UpdateTransitionVisual(transition);
        }
    }

    // ── Helpers de desenho das transicoes ─────────────────────────────────────

    // Cria uma imagem fina (sem sprite = retangulo solido) usada como pedaco de linha.
    private RectTransform CreateLineImage(Transform parent)
    {
        GameObject go = new GameObject("Seg", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.color = lineColor;
        img.raycastTarget = false; // nao bloqueia cliques nos estados
        return go.GetComponent<RectTransform>();
    }

    // Posiciona/rotaciona um segmento para ir do ponto a ate o ponto b.
    private void PlaceSegment(RectTransform seg, Vector2 a, Vector2 b, float thickness)
    {
        Vector2 d = b - a;
        float len = Mathf.Max(d.magnitude, 0.01f);
        seg.anchoredPosition = (a + b) * 0.5f;
        seg.sizeDelta = new Vector2(len + 1f, thickness); // +1 para os pedacos se sobreporem um pouco
        seg.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
    }

    // Posiciona uma farpa da seta saindo da ponta (tip) num dado angulo.
    private void PlaceBarb(RectTransform barb, Vector2 tip, float angleDeg)
    {
        float rad = angleDeg * Mathf.Deg2Rad;
        Vector2 d = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
        PlaceSegment(barb, tip, tip + d * ArrowLen, LineThickness);
    }

    // Calcula a curvatura (mesma logica do projeto de referencia):
    // +45 se existe a transicao inversa; transicoes paralelas se espalham de 30 em 30.
    private float ComputeCurvature(TransitionVisual t)
    {
        bool hasReverse = false;
        int sameDirCount = 0;
        int sameDirIndex = 0;
        foreach (TransitionVisual o in createdTransitions)
        {
            if (t.FromState != t.ToState && o.FromState == t.ToState && o.ToState == t.FromState)
            {
                hasReverse = true;
            }
            if (o.FromState == t.FromState && o.ToState == t.ToState)
            {
                if (o == t)
                {
                    sameDirIndex = sameDirCount;
                }
                sameDirCount++;
            }
        }
        float baseCurve = hasReverse ? 45f : 0f;
        return baseCurve + (sameDirIndex - (sameDirCount - 1) / 2f) * 30f;
    }

    private static Vector2 QuadBezier(Vector2 p0, Vector2 pc, Vector2 p1, float t)
    {
        float u = 1f - t;
        return u * u * p0 + 2f * u * t * pc + t * t * p1;
    }

    private static Vector2 CubicBezier(Vector2 p0, Vector2 c1, Vector2 c2, Vector2 p1, float t)
    {
        float u = 1f - t;
        return u * u * u * p0 + 3f * u * u * t * c1 + 3f * u * t * t * c2 + t * t * t * p1;
    }

    // Quando um estado e arrastado, atualizo todas as linhas ligadas a ele.
    private void RefreshTransitionsFor(RectTransform state)
    {
        foreach (TransitionVisual transition in createdTransitions)
        {
            if (transition.FromState == state || transition.ToState == state)
            {
                UpdateTransitionVisual(transition);
            }
        }

        // A seta de inicial tambem acompanha o estado.
        AutomatonState model = GetModel(state);
        if (model != null && model.IsStart)
        {
            UpdateStartArrow(state, true);
        }
    }

    private RectTransform FindStateAtMouse()
    {
        // Procuro de tras para frente para pegar primeiro o estado que esta mais "por cima".
        Canvas canvas = workspace.GetComponentInParent<Canvas>();
        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

        for (int i = workspace.childCount - 1; i >= 0; i--)
        {
            RectTransform child = workspace.GetChild(i) as RectTransform;
            bool isState = child != null && child.name.StartsWith("State_");
            if (isState && RectTransformUtility.RectangleContainsScreenPoint(child, Input.mousePosition, uiCamera))
            {
                return child;
            }
        }

        return null;
    }

    private AutomatonState GetModel(RectTransform state)
    {
        return state != null && stateModels.ContainsKey(state) ? stateModels[state] : null;
    }

    // Marca/desmarca um estado como final e atualiza o anel duplo verde.
    private void ToggleAcceptState(RectTransform state)
    {
        AutomatonState model = GetModel(state);
        if (model == null)
        {
            return;
        }

        model.IsAccept = !model.IsAccept;
        UpdateAcceptRing(state, model.IsAccept);
    }

    // Desenha (ou remove) o anel externo verde que marca estado de aceitacao.
    private void UpdateAcceptRing(RectTransform state, bool isAccept)
    {
        Transform existing = state.Find("AcceptRing");
        if (!isAccept)
        {
            if (existing != null)
            {
                Destroy(existing.gameObject);
            }
            return;
        }

        if (existing != null)
        {
            return; // ja tem anel
        }

        GameObject ring = new GameObject("AcceptRing", typeof(RectTransform), typeof(Image));
        ring.transform.SetParent(state, false);
        ring.transform.SetAsFirstSibling(); // fica atras do circulo principal

        RectTransform ringRect = ring.GetComponent<RectTransform>();
        ringRect.anchorMin = Vector2.zero;
        ringRect.anchorMax = Vector2.one;
        ringRect.offsetMin = new Vector2(-7f, -7f);
        ringRect.offsetMax = new Vector2(7f, 7f);

        Image ringImage = ring.GetComponent<Image>();
        ringImage.sprite = stateSprite;
        ringImage.color = acceptColor;
    }

    // Desenha (ou atualiza) a seta amarela "inicio" a esquerda do estado inicial.
    private void UpdateStartArrow(RectTransform state, bool isStart)
    {
        Transform existing = state.Find("StartArrow");
        if (!isStart)
        {
            if (existing != null)
            {
                Destroy(existing.gameObject);
            }
            return;
        }

        GameObject arrow = existing != null ? existing.gameObject : new GameObject("StartArrow", typeof(RectTransform), typeof(TextMeshProUGUI));
        arrow.transform.SetParent(state, false);

        RectTransform arrowRect = arrow.GetComponent<RectTransform>();
        arrowRect.sizeDelta = new Vector2(60f, 30f);
        arrowRect.anchoredPosition = new Vector2(-58f, 0f);

        TextMeshProUGUI arrowText = arrow.GetComponent<TextMeshProUGUI>();
        arrowText.text = "inicio →";
        arrowText.fontSize = 16f;
        arrowText.alignment = TextAlignmentOptions.Right;
        arrowText.color = startColor;
    }

    private void DeleteState(RectTransform state)
    {
        AutomatonState model = GetModel(state);

        // Antes de destruir o estado, removo toda transicao ligada a ele
        // (tanto o desenho quanto o registro logico).
        for (int i = createdTransitions.Count - 1; i >= 0; i--)
        {
            TransitionVisual transition = createdTransitions[i];
            bool isConnected = transition.FromState == state || transition.ToState == state;

            if (!isConnected)
            {
                continue;
            }

            automaton.Transitions.Remove(transition.Model);
            Destroy(transition.Container);
            Destroy(transition.LabelObject);
            createdTransitions.RemoveAt(i);
        }

        if (transitionStartState == state)
        {
            transitionStartState = null;
        }

        if (draggedState == state)
        {
            draggedState = null;
        }

        // Removo o estado do modelo logico.
        if (model != null)
        {
            automaton.States.Remove(model);
            stateModels.Remove(state);

            // Se o estado apagado era o inicial e ainda restam estados,
            // promovo o primeiro restante a inicial (o automato sempre precisa de um).
            if (model.IsStart && automaton.States.Count > 0)
            {
                AutomatonState newStart = automaton.States[0];
                newStart.IsStart = true;
                RectTransform newStartRect = FindRectByModel(newStart);
                if (newStartRect != null)
                {
                    UpdateStartArrow(newStartRect, true);
                }
            }
        }

        Destroy(state.gameObject);
    }

    private RectTransform FindRectByModel(AutomatonState model)
    {
        foreach (var pair in stateModels)
        {
            if (pair.Value == model)
            {
                return pair.Key;
            }
        }
        return null;
    }

    private void ResetAutomaton()
    {
        // Apago todos os objetos criados dentro do Workspace.
        for (int i = workspace.childCount - 1; i >= 0; i--)
        {
            Destroy(workspace.GetChild(i).gameObject);
        }

        createdTransitions.Clear();
        automaton.States.Clear();
        automaton.Transitions.Clear();
        stateModels.Clear();
        draggedState = null;
        transitionStartState = null;
        stateCount = 0;

        if (resultText != null)
        {
            resultText.text = "";
        }

        SetTool(BuilderTool.Select);
    }

    // ─── Teste / Simulacao ────────────────────────────────────────────────────

    // Chamado pelo botao "Testar" e pelo Enter no campo: simula a palavra digitada.
    private void TestTypedWord()
    {
        string word = testInputField != null ? testInputField.text.Trim() : "";
        SimulationResult result = automaton.Simulate(word);

        if (result == null)
        {
            ShowResult("Defina um estado inicial primeiro. Crie um estado (o primeiro vira inicial).", errorColor);
            return;
        }

        // Monta o caminho percorrido: q0 --a--> q1 --b--> q2
        System.Text.StringBuilder path = new System.Text.StringBuilder();
        for (int i = 0; i < result.PathStates.Count; i++)
        {
            if (i > 0)
            {
                path.Append(" --").Append(result.PathSymbols[i - 1]).Append("--> ");
            }
            path.Append(result.PathStates[i]);
        }

        string shownWord = string.IsNullOrEmpty(word) ? "(vazia)" : word;
        string verdict = result.Accepted ? "ACEITA" : "REJEITA";
        string extra = result.DeadEnd ? "  (travou: sem transicao para '" + result.DeadSymbol + "')" : "";

        ShowResult("Palavra \"" + shownWord + "\": " + verdict + "\n" + path + extra,
                   result.Accepted ? successColor : errorColor);
    }

    private void ShowResult(string message, Color color)
    {
        if (resultText != null)
        {
            resultText.text = message;
            resultText.color = color;
        }

        Debug.Log(message);
    }

    // ─── API publica para o controle de fases (passo 3) ───────────────────────

    // Limpa o workspace ao entrar numa nova fase (apaga estados/transicoes).
    public void ResetForNewPhase()
    {
        ResetAutomaton();
    }

    // Permite a fase definir o alfabeto valido (ex.: a/b ou 0/1).
    public void SetAlphabet(string[] symbols)
    {
        if (symbols != null && symbols.Length > 0)
        {
            alphabet = symbols;
            SetTransitionSymbol(alphabet[0]);
        }
    }

    // Define o texto do objetivo fixo no topo do editor.
    public void SetObjectiveText(string text)
    {
        if (objectiveText != null)
        {
            objectiveText.text = text;
        }
    }

    // Da acesso ao modelo logico para o sistema de fases rodar a bateria de testes.
    public Automaton CurrentAutomaton => automaton;

    private void SetTool(BuilderTool tool)
    {
        // Troca a ferramenta ativa e cancela qualquer transicao incompleta.
        currentTool = tool;
        transitionStartState = null;

        SetButtonColor(selectButton, tool == BuilderTool.Select);
        SetButtonColor(stateButton, tool == BuilderTool.State);
        SetButtonColor(transitionButton, tool == BuilderTool.Transition);
        SetButtonColor(deleteButton, tool == BuilderTool.Delete);

        Image resetImage = resetButton.GetComponent<Image>();
        resetImage.color = resetButtonColor;
    }

    private void SetButtonColor(Button button, bool selected)
    {
        // Destaque visual da ferramenta ativa.
        Image image = button.GetComponent<Image>();
        image.color = selected ? activeButtonColor : normalButtonColor;
    }

    private Sprite CreateCircleSprite(int size, Color color)
    {
        // Gera uma textura circular pixel por pixel e transforma em Sprite.
        // Isso evita precisar importar um asset so para desenhar os estados.
        Texture2D texture = new Texture2D(size, size);
        texture.filterMode = FilterMode.Bilinear;

        Vector2 center = new Vector2(size / 2f, size / 2f);
        float radius = size / 2f - 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                texture.SetPixel(x, y, distance <= radius ? color : Color.clear);
            }
        }

        texture.Apply();

        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }
}
