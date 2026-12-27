# Jogo de Resgate com Drone (nome provisório)

Roguelike em que o jogador pilota um drone de resgate, pela câmera dele, em cidades atingidas por terremotos e outros desastres naturais.

**Fase atual:** mapa e carreira (seção 6). O protótipo respondeu que voar dentro de um prédio destruído e escolher quem salvar é divertido: o Bill jogou, gostou e decidiu continuar.

Legenda: **[Definido]** decidido pelo Bill · **[Proposta]** sugestão a validar · **[TODO]** ainda não definido

---

## 1. Definido

- [Definido] Resgate com drone em cidades, após terremotos e desastres naturais
- [Definido] Roguelike com evoluções e missões cada vez mais difíceis
- [Definido] Pilotagem direta do drone, com visão pela câmera
- [Definido] Visual low-poly, usando pacotes prontos se forem bons
- [Definido] Haverá uma árvore de habilidades completa, a ser desenhada depois (seção 5)
- [Definido] Mapa como centro do jogo: lugares piscam ("pingam") no mapa, o jogador escolhe um e faz as missões dele
- [Definido] Lugares do mapa são compráveis, com dinheiro virtual do jogo
- [Definido] Tudo é operado por acesso remoto: o jogador cria um usuário, interage na tela e progride por ela, com conta salário etc.
- [Definido] Comprar um lugar libera as missões da região e serve de base, com mais alcance de sinal e bateria
- [Definido] Quando a run acaba, a conta e os lugares continuam. O drone não some: dá para trazê-lo de volta ou levá-lo a um ponto de manutenção
- [Definido] O usuário existe só no jogo, para dar nome ao save. Save único, sem conta online
- [Definido] Só dinheiro do jogo; nada é comprado com dinheiro real
- [Definido] Drone de 4 hélices que pode ter defeito, com som de hélice enroscando ao encostar
- [Definido] O drone marca a vítima e guia a equipe de solo; não carrega pessoas
- [Definido] Vítima não salva a tempo: o sinal se perde e o relatório final registra. Tom sóbrio, sem cena forte
- [Definido] Visual de bodycam apenas ao pilotar o drone (não no mapa)

## 2. Pilar do jogo [Proposta]

**Decisão sob pressão.** Há três vítimas e bateria para duas: quem vai primeiro? Toda mecânica nova deve reforçar essa escolha.

Loop da missão:

1. **Procurar:** câmera térmica, microfone, sinal de celular
2. **Avaliar:** tempo, estado e risco de cada vítima
3. **Agir:** entregar kit, abrir caminho, içar ou guiar a equipe de solo
4. **Arriscar ou voltar:** salvar mais um ou garantir a bateria do retorno

## 3. Sistemas [Proposta]

### Drone
- Voo assistido: para no ar ao soltar o controle
- Batida leve custa bateria ou sinal; não destrói o drone
- Perder o drone não encerra a run: dá para recuperar as peças com o reserva
- A interface é a tela do drone: ruído com sinal fraco, lente rachada, bateria piscando

### Desastres
| Desastre | Efeito na jogabilidade |
|---|---|
| Terremoto (primeiro) | Espaços apertados; réplicas mudam o mapa |
| Enchente | A água sobe e elimina áreas baixas |
| Incêndio | Fumaça cega a câmera; calor danifica e atrapalha o térmico |
| Furacão | Vento empurra; o olho dá uma janela de calma |

### Geração procedural, em camadas
1. **Bairro:** grid de 4 a 8 quarteirões; o resto é silhueta
2. **Prédios:** 3 a 6 exploráveis; os demais são só fachada
3. **Cômodos:** módulos feitos à mão, com pontos de variação de móveis
4. **Dano:** inclina piso, derruba parede, tomba móveis, abre buracos
5. **Vítimas e rotas:** por último, validando que existe caminho em que o drone cabe

Regras:
- Detalhe só onde o drone entra; interiores carregam por proximidade
- Objetos contam história e servem de pista (berço, mesa posta, celular tocando)
- Desabamentos são preparados e disparados nas réplicas, sem física real em tudo

### Missões
- O jogador escolhe entre rota segura e rota arriscada com recompensa melhor
- Modificadores: noite, sinal ruim, desastre duplo

### Mapa e central remota
O que está definido fica na seção 1. Em aberto:
- [Proposta] Cada missão é um plantão: salário de R$ 400 mais R$ 150 por vítima localizada, vezes o risco do lugar (1 a 3). Sem nenhuma vítima localizada, não há pagamento
- [Proposta] Perder o drone custa R$ 350 de recuperação; a conta nunca fica negativa
- [Proposta] Cada base vizinha faz a bateria durar 10% mais na missão
- [Proposta] O risco do lugar encurta os prazos e deixa as réplicas mais fortes
- [Proposta] Visual do mapa: a cidade à noite, sem luz depois do terremoto. Lugar com base fica aceso; chamado pulsa no chão
- [TODO] Alcance de sinal: ainda não existe no jogo; quando existir, as bases vizinhas também o aumentam
- [TODO] No que mais se gasta, além de lugares e recuperação do drone
- [TODO] Quanto custa e quanto demora a manutenção, e o que acontece com as peças danificadas

## 4. Técnica [Proposta]

- **Engine:** Unity com URP
- **Arquitetura:** lógica em C# puro, sem depender de `UnityEngine`, separada da camada visual
- **Seeds:** toda geração é determinística; a mesma seed gera o mesmo mapa
- **Ambiente:** desenvolvimento local; nuvem depois, para simulações em massa e builds
- **Arte do protótipo:** Kenney Furniture Kit e City Kit Commercial (gratuitos)
- **Arte futura, se o protótipo funcionar:** avaliar Synty POLYGON ou The City Ruins
- **Interiores:** paredes, pisos e lajes próprios, em módulos (ProBuilder)

## 5. Árvore de habilidades [TODO]

> **Não implementar ainda.** Será desenhada com o Bill depois que o protótipo validar o voo. Não inventar habilidades, custos ou ramos por conta própria.

A definir:
- [ ] Quais são os ramos
- [ ] O que é permanente e o que vale só na run
- [ ] Qual é a moeda e como se ganha
- [ ] Quantidade de habilidades e profundidade da árvore
- [ ] Se dá para redistribuir pontos
- [ ] Se a árvore é única ou por tipo de drone
- [ ] Como ela se liga à dificuldade das missões

Ideias já levantadas, como ponto de partida:
- Peças com troca real: garra forte pesa e gasta bateria; drone pequeno entra em frestas, mas não carrega ninguém
- Permanente: novos chassis, sensores e bases
- Priorizar opções novas em vez de só aumentar números

Preparação permitida agora: manter os atributos do drone (bateria, velocidade, peso, alcance do sinal) em dados configuráveis, não fixos no código.

## 6. Plano do protótipo

Uma tarefa por vez. Só avançar depois que o Bill testar.

- [x] **1. Controle do drone** em uma sala simples
  - Para em até 0,5 s ao soltar o controle (valor inicial, ajustar jogando)
  - Atravessa uma porta sem frustração
- [x] **2. Sala com colisão e bateria**
  - Batida leve consome bateria; bateria zerada derruba o drone
  - Cada hélice tem dano próprio: o drone fica mais lento e puxa para o lado danificado
  - Som de hélice enroscando e visual de bodycam
- [x] **3. Uma vítima para encontrar**
  - Localizar, confirmar e voltar à base
  - [Definido] A base é o ponto de manutenção: recarrega e conserta o drone pousado nela
  - [Proposta] A vítima bate em um cano e o som indica a direção; confirmar é manter a vítima na mira segurando um botão
- [x] **4. Prédio de 3 andares**, com 5 tipos de cômodo e 3 vítimas
  - Quarto, sala, cozinha, banheiro e escritório; a planta muda com a seed
  - [Proposta] O painel mostra andar, estado e tempo de cada vítima; o cômodo precisa ser achado
  - [Proposta] Prazos: crítico 110 s, grave 180 s, estável 270 s. A base recarrega devagar (5% por segundo)
  - [Proposta] Se a bateria acaba, a missão termina, mas quem já foi marcado é salvo
- [x] **5. Réplicas** que mudam as rotas
  - [Proposta] A primeira vem entre 40 e 55 s; as outras, a cada 45 a 65 s, com 3 s de aviso
  - [Proposta] Cada uma abre até 2 passagens e fecha até 4; o som do desabamento indica onde
  - Nenhum cômodo fica sem caminho, e nada desaba em cima do drone
- [x] **6. Decisão:** é divertido? Continuar, ajustar ou parar. **Resposta: continuar**

### Fase 2: mapa e carreira

- [ ] **7. Central remota:** criar o operador, ver o mapa, atender chamados, receber salário e comprar lugares, com save único

**Ainda fora:** árvore de habilidades, cidade explorável, outros desastres, arte final.

## 7. Como o agente deve trabalhar

1. Pegar uma tarefa pequena, com critério de aceite claro
2. Implementar, compilar e ler o console até não haver erros
3. Rodar os testes e verificar a cena por screenshot
4. Informar o que foi feito, o que não foi testado e como o Bill pode jogar
5. Esperar o retorno do Bill antes da próxima tarefa

Regras:
- O agente avalia erros, desempenho e se as vítimas são alcançáveis. **Se é divertido, só o Bill avalia.**
- Não transformar uma [Proposta] em definição sem confirmação
- Não comprar nem adicionar pacotes pagos
- Atualizar este arquivo quando uma decisão mudar

Mais tarde, com o gerador pronto: criar um bot que joga centenas de seeds e registra vítimas inalcançáveis, bateria insuficiente e pontos em que o drone trava.

## 8. Decisões em aberto [TODO]

- [ ] Nome do jogo
- [ ] Árvore de habilidades (seção 5)
- [ ] Mapa, compra de lugares e conta salário (seção 3)
- [ ] Plataforma: PC, controle, mobile
- [ ] Duração de uma missão e de uma run
- [ ] O que encerra uma run
