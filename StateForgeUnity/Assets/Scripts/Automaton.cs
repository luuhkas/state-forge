using System.Collections.Generic;

// ─────────────────────────────────────────────────────────────────────────────
// Modelo LOGICO de um AFD (Automato Finito Deterministico).
// Este arquivo nao tem NADA de Unity de proposito: e logica pura.
// Separar "o cerebro" (esta classe) da "tela" (o construtor visual) deixa o
// codigo facil de testar, de entender e de apresentar.
// ─────────────────────────────────────────────────────────────────────────────

// Um estado do automato. Ex.: q0 (inicial), q2 (final).
public class AutomatonState
{
    public string Label;    // nome mostrado: "q0", "q1"...
    public bool IsStart;    // e o estado inicial? (so pode haver um)
    public bool IsAccept;   // e um estado de aceitacao/final?
}

// Uma transicao: "estando em From e lendo Symbol, vou para To".
public class AutomatonTransition
{
    public string From;     // label do estado de origem
    public string To;       // label do estado de destino
    public string Symbol;   // simbolo lido: "a", "b", "0", "1"...
}

// Resultado de simular uma palavra: guarda o caminho percorrido e o veredito.
public class SimulationResult
{
    public List<string> PathStates = new List<string>();   // estados visitados, em ordem
    public List<string> PathSymbols = new List<string>();  // simbolos lidos (1 a menos que estados)
    public bool Accepted;        // a palavra foi aceita?
    public bool DeadEnd;         // travou por falta de transicao para o simbolo lido
    public string LastState;     // ultimo estado alcancado
    public string DeadSymbol;    // simbolo que causou o travamento (quando DeadEnd)
}

// O automato em si: uma lista de estados, uma lista de transicoes e a simulacao.
public class Automaton
{
    public List<AutomatonState> States = new List<AutomatonState>();
    public List<AutomatonTransition> Transitions = new List<AutomatonTransition>();

    // Devolve o estado inicial (ou null se o jogador ainda nao marcou nenhum).
    public AutomatonState StartState
    {
        get { return States.Find(s => s.IsStart); }
    }

    // Procura um estado pelo nome.
    public AutomatonState FindState(string label)
    {
        return States.Find(s => s.Label == label);
    }

    // Monta um mapa: origem -> (simbolo -> destino).
    // Como o automato e DETERMINISTICO, guardamos apenas a PRIMEIRA transicao
    // de cada par (origem, simbolo). Se o jogador criar duas saidas iguais,
    // valera a primeira.
    private Dictionary<string, Dictionary<string, string>> BuildTransitionMap()
    {
        var map = new Dictionary<string, Dictionary<string, string>>();
        foreach (var t in Transitions)
        {
            if (!map.ContainsKey(t.From))
            {
                map[t.From] = new Dictionary<string, string>();
            }

            if (!map[t.From].ContainsKey(t.Symbol))
            {
                map[t.From][t.Symbol] = t.To;
            }
        }
        return map;
    }

    // Simula uma palavra letra a letra, comecando no estado inicial.
    // Devolve null se nao houver estado inicial definido.
    public SimulationResult Simulate(string word)
    {
        var start = StartState;
        if (start == null)
        {
            return null;
        }

        var result = new SimulationResult();
        var map = BuildTransitionMap();
        string current = start.Label;
        result.PathStates.Add(current);

        // Le cada caractere da palavra e tenta caminhar pelo automato.
        foreach (char c in word)
        {
            string symbol = c.ToString();
            bool hasTransition = map.ContainsKey(current) && map[current].ContainsKey(symbol);

            if (!hasTransition)
            {
                // Nao existe saida para esse simbolo: caminho morto.
                result.DeadEnd = true;
                result.DeadSymbol = symbol;
                break;
            }

            current = map[current][symbol];
            result.PathStates.Add(current);
            result.PathSymbols.Add(symbol);
        }

        result.LastState = current;

        // Aceita se NAO travou no meio e terminou num estado de aceitacao.
        var lastStateObj = FindState(current);
        result.Accepted = !result.DeadEnd && lastStateObj != null && lastStateObj.IsAccept;

        return result;
    }
}
