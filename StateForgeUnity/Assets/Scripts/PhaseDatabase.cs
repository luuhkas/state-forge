using System.Collections.Generic;

// ─────────────────────────────────────────────────────────────────────────────
// Dados das fases do jogo. Tambem e logica pura (sem Unity).
// Cada fase = uma porta da Academia = uma linguagem que o jogador precisa
// reconhecer construindo o automato certo.
//
// Manter as fases aqui, separadas do codigo de tela, deixa facil adicionar,
// remover ou ajustar desafios sem mexer na logica do jogo.
// ─────────────────────────────────────────────────────────────────────────────

// Um caso de teste: uma palavra e se o automato correto deve aceita-la ou nao.
public class PhaseTestCase
{
    public string Word;
    public bool ShouldAccept;

    public PhaseTestCase(string word, bool shouldAccept)
    {
        Word = word;
        ShouldAccept = shouldAccept;
    }
}

// A definicao completa de uma fase/porta.
public class PhaseDefinition
{
    public int Number;            // 1, 2, 3, 4
    public string Title;          // ex.: "A Porta do Sufixo"
    public string Concept;        // o conceito que a fase ensina
    public string Objective;      // a linguagem em portugues claro
    public string[] Alphabet;     // simbolos validos, ex.: { "a", "b" }
    public string MentorBriefing; // a fala do avatar/mentor (balao)
    public string Hint;           // dica pedagogica
    public int RewardXP;          // XP ganho ao concluir
    public List<PhaseTestCase> TestCases; // bateria de testes automaticos
}

// Provedor estatico com todas as fases na ordem de progressao.
public static class PhaseDatabase
{
    public static List<PhaseDefinition> CreatePhases()
    {
        return new List<PhaseDefinition>
        {
            // ── FASE 1 ────────────────────────────────────────────────────────
            new PhaseDefinition
            {
                Number = 1,
                Title = "A Porta do Sufixo",
                Concept = "Estado inicial, estado final e transicoes.",
                Objective = "Aceitar toda palavra que TERMINA em \"ab\".",
                Alphabet = new[] { "a", "b" },
                MentorBriefing =
                    "Bem-vindo, aprendiz! Esta porta so abre para palavras que TERMINAM em \"ab\".\n" +
                    "Crie os estados, marque um como inicial e outro como final, e ligue as transicoes " +
                    "com 'a' e 'b'. Construa e teste!",
                Hint = "Pense em 3 estados: um inicial, um que lembra que voce acabou de ler 'a', " +
                       "e um final alcancado quando logo depois vem 'b'.",
                RewardXP = 100,
                TestCases = new List<PhaseTestCase>
                {
                    new PhaseTestCase("ab", true),
                    new PhaseTestCase("aab", true),
                    new PhaseTestCase("abab", true),
                    new PhaseTestCase("bbab", true),
                    new PhaseTestCase("a", false),
                    new PhaseTestCase("b", false),
                    new PhaseTestCase("ba", false),
                    new PhaseTestCase("abb", false),
                    new PhaseTestCase("", false),
                }
            },

            // ── FASE 2 ────────────────────────────────────────────────────────
            new PhaseDefinition
            {
                Number = 2,
                Title = "A Porta do Inicio",
                Concept = "Estado de rejeicao definitiva (estado \"morto\"/lixo).",
                Objective = "Aceitar toda palavra que COMECA com \"a\".",
                Alphabet = new[] { "a", "b" },
                MentorBriefing =
                    "Agora preste atencao no primeiro simbolo! Esta porta aceita palavras que COMECAM com 'a'.\n" +
                    "Se a palavra comecar com 'b', ela nunca pode ser aceita: leve-a para um estado " +
                    "\"morto\" do qual nao se sai.",
                Hint = "Do estado inicial: lendo 'a' va para um estado de aceitacao; lendo 'b' va para " +
                       "um estado morto que rejeita tudo dali em diante.",
                RewardXP = 120,
                TestCases = new List<PhaseTestCase>
                {
                    new PhaseTestCase("a", true),
                    new PhaseTestCase("ab", true),
                    new PhaseTestCase("aab", true),
                    new PhaseTestCase("abbb", true),
                    new PhaseTestCase("b", false),
                    new PhaseTestCase("ba", false),
                    new PhaseTestCase("bbb", false),
                    new PhaseTestCase("", false),
                }
            },

            // ── FASE 3 ────────────────────────────────────────────────────────
            new PhaseDefinition
            {
                Number = 3,
                Title = "A Porta da Memoria",
                Concept = "Usar estados para LEMBRAR o que ja foi lido.",
                Objective = "Aceitar toda palavra que CONTEM \"aa\" em algum lugar.",
                Alphabet = new[] { "a", "b" },
                MentorBriefing =
                    "Esta porta exige memoria! Ela aceita qualquer palavra que tenha \"aa\" em algum ponto.\n" +
                    "Use um estado para lembrar que voce 'acabou de ver um a'. Se vier outro 'a', achou o 'aa' " +
                    "e nao precisa mais procurar.",
                Hint = "3 estados: 'ainda nao vi aa', 'acabei de ver um a' e 'ja achei aa' (final, " +
                       "que aceita o resto da palavra inteira).",
                RewardXP = 150,
                TestCases = new List<PhaseTestCase>
                {
                    new PhaseTestCase("aa", true),
                    new PhaseTestCase("baa", true),
                    new PhaseTestCase("aab", true),
                    new PhaseTestCase("babaab", true),
                    new PhaseTestCase("a", false),
                    new PhaseTestCase("ab", false),
                    new PhaseTestCase("abab", false),
                    new PhaseTestCase("b", false),
                    new PhaseTestCase("", false),
                }
            },

            // ── FASE 4 ────────────────────────────────────────────────────────
            new PhaseDefinition
            {
                Number = 4,
                Title = "A Porta da Paridade",
                Concept = "Alternar entre estados para contar paridade (par/impar).",
                Objective = "Aceitar palavras binarias com um numero PAR de '1's.",
                Alphabet = new[] { "0", "1" },
                MentorBriefing =
                    "Desafio final! Alfabeto 0 e 1. Esta porta aceita palavras com uma quantidade PAR de '1's " +
                    "(zero tambem e par!).\n" +
                    "O '0' nao muda nada; cada '1' alterna entre 'par' e 'impar'. O estado inicial ja e final, " +
                    "pois a palavra vazia tem zero '1's.",
                Hint = "Apenas 2 estados: 'par' (inicial e final) e 'impar'. Ler '1' troca entre eles; " +
                       "ler '0' fica no mesmo.",
                RewardXP = 200,
                TestCases = new List<PhaseTestCase>
                {
                    new PhaseTestCase("", true),
                    new PhaseTestCase("0", true),
                    new PhaseTestCase("11", true),
                    new PhaseTestCase("1010", true),
                    new PhaseTestCase("00", true),
                    new PhaseTestCase("1", false),
                    new PhaseTestCase("10", false),
                    new PhaseTestCase("111", false),
                    new PhaseTestCase("1101", false),
                }
            },
        };
    }
}
