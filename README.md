# State Forge

**Jogo Educacional para o Ensino de Autômatos Finitos Determinísticos (AFD)**

Projeto desenvolvido em **Unity 6** para a disciplina **OPEIE – Informática na Educação** (UTFPR – Campus Santa Helena), sob orientação do **Prof. Djonatham Cauã Fritzen Christ**.

**Autor:** Lucas Silva Maués — RA 2476878

---

## 🎮 Sobre o projeto

Autômatos Finitos Determinísticos costumam ser ensinados de forma estática, só no quadro. O **State Forge** transforma esse conteúdo abstrato em uma experiência prática: o aluno **constrói** seus próprios autômatos, **testa** palavras e **vê** a simulação acontecendo, recebendo retorno imediato.

O jogador escolhe um avatar (que vira seu **mentor**) e percorre **4 portas/fases** de dificuldade crescente, construindo um AFD que reconheça a linguagem de cada desafio.

## 🚪 As 4 fases

| Fase | Desafio | Alfabeto |
|---|---|---|
| 1 — A Porta do Sufixo | Aceitar palavras que **terminam em "ab"** | a, b |
| 2 — A Porta do Início | Aceitar palavras que **começam com "a"** | a, b |
| 3 — A Porta da Memória | Aceitar palavras que **contêm "aa"** | a, b |
| 4 — A Porta da Paridade | Aceitar palavras com **número par de "1"s** | 0, 1 |

## 🕹️ Como jogar

- **Select** — clique para selecionar; arraste para mover; **duplo-clique** num estado marca/desmarca como **final** (anel verde).
- **State** — clique no espaço para criar um estado (o 1º vira o **inicial**).
- **Transition (a/b)** — escolha o símbolo e ligue **origem → destino** (mesmo estado = laço).
- **Delete** — clique num estado para apagá-lo. **Reset** — limpa tudo.
- Digite uma palavra e clique em **Testar**; conclua a fase em **Validar Fase**.

## 🛠️ Tecnologias

- **Unity 6 (Universal 2D)** — motor do jogo
- **C# / .NET** — lógica (motor do AFD, simulação, validação)
- **TextMeshPro** — interface

## 📁 Estrutura

- `StateForgeUnity/` — projeto Unity (código em `Assets/Scripts`)
- `Entrega/` — documentação de requisitos (PDF) e apresentação (PDF)

## 📄 Documentação

A documentação de requisitos completa (Termo de Abertura, requisitos RF/RNF/RP, casos de uso, diagramas e protótipos) está em:
`Entrega/Documentação de Requisitos - State Forge.pdf`

## 🎥 Vídeo da apresentação

▶️ **[LINK DO VÍDEO AQUI]**
