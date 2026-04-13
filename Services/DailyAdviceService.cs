// MindPath.Mobile — DailyAdviceService.cs
// Serviço de Jornada de Evolução Diária
//
// Algoritmo de seleção (PhD em Psicologia Comportamental):
//   1. Neuroticismo > 65 → foco em regulação emocional (prioridade clínica)
//   2. Caso contrário  → foco no traço com MENOR score
//   3. Rotação por dia do ano (DayOfYear % count) → mensagem diferente a cada dia
//
// Categorias de mensagens baseadas em:
//   • TCC   — Terapia Cognitivo-Comportamental
//   • CNV   — Comunicação Não-Violenta (Marshall Rosenberg)
//   • SPS   — Psicologia Positiva / Autoestima
//   • Mind  — Mindfulness e regulação emocional
//   • Soft  — Etiqueta social, simpatia e ética profissional
//   • Micro — Micro-desafios comportamentais progressivos

using MindPath.Mobile.Models;
using MindPath.Mobile.Repositories;

namespace MindPath.Mobile.Services;

public sealed class DailyAdviceService : IDailyAdviceService
{
    // ══════════════════════════════════════════════════
    // BANCO DE MENSAGENS — 12 por traço (60 total)
    // ══════════════════════════════════════════════════

    private static readonly IReadOnlyList<DailyAdvice> _opennessAdvice =
    [
        new("Sabor de Aventura",
            "Micro-desafio · Abertura",
            "A curiosidade é o músculo da criatividade. Pequenas experiências novas constroem redes neurais de flexibilidade cognitiva, tornando você mais adaptável e criativo ao longo do tempo.",
            "Hoje, experimente um restaurante de culinária que você nunca provou. Observe os sabores sem julgamento — apenas curiosidade.",
            "Micro-desafio", "🌍",
            PersonalityTrait.Openness, 1),

        new("Arte sem Regras",
            "Micro-desafio · Abertura",
            "A expressão artística ativa regiões cerebrais associadas à empatia e ao pensamento divergente. Você não precisa ser artista para se beneficiar — o processo importa mais que o resultado.",
            "Pegue um papel e pinte ou desenhe por 10 minutos sem objetivo. Sem julgamento, apenas fluxo.",
            "Micro-desafio", "🎨",
            PersonalityTrait.Openness, 1),

        new("Perspectiva Diferente",
            "TCC · Abertura",
            "Mudar de perspectiva é uma técnica central da TCC para combater o pensamento rígido. Quando conseguimos ver o mundo pelos olhos de outra pessoa, nossa tolerância à incerteza aumenta.",
            "Leia por 15 minutos um artigo sobre um tema que você nunca consideraria interessante. O que você aprendeu de surpreendente?",
            "TCC", "🔄",
            PersonalityTrait.Openness, 2),

        new("Rota do Desconhecido",
            "Micro-desafio · Abertura",
            "A rotina nos dá segurança, mas também nos limita. A psicologia evolucionária mostra que pequenas variações na rota diária ativam o sistema de recompensa e aumentam o bem-estar.",
            "Volte para casa hoje por um caminho diferente do habitual. Observe três coisas que você nunca havia notado.",
            "Micro-desafio", "🗺️",
            PersonalityTrait.Openness, 1),

        new("Escuta Musical",
            "Psicologia Positiva · Abertura",
            "A exposição a novos gêneros musicais ativa o córtex pré-frontal e aumenta a flexibilidade cognitiva. A dopamina liberada pela música desconhecida é a mesma do aprendizado.",
            "Escolha um gênero musical que você nunca ouviu (ex: jazz, bossanova, K-pop, clássico) e escute um álbum completo enquanto faz outra tarefa.",
            "Autoestima", "🎵",
            PersonalityTrait.Openness, 1),

        new("Conversa com um Estranho",
            "Soft Skills · Abertura",
            "A abertura social é uma soft skill valorizada em ambientes profissionais. Pesquisas mostram que conversar com desconhecidos aumenta o bem-estar diário mais do que imaginamos.",
            "Inicie uma conversa gentil com alguém que você normalmente não falaria — no café, no elevador, na fila. Uma pergunta genuína é o suficiente.",
            "Soft Skills", "💬",
            PersonalityTrait.Openness, 2),

        new("Questionar o Certo",
            "TCC · Abertura",
            "A abertura à experiência inclui abertura intelectual: a capacidade de questionar crenças próprias. Isso não é fraqueza — é o sinal mais claro de maturidade cognitiva.",
            "Identifique uma crença que você sempre considerou verdade. Pesquise por 10 minutos argumentos contrários a ela com mente aberta.",
            "TCC", "🤔",
            PersonalityTrait.Openness, 3),

        new("Criar sem Critério",
            "Psicologia Positiva · Abertura",
            "O estado de 'flow' (Csikszentmihalyi) é alcançado quando o desafio equilibra a habilidade. Atividades criativas sem propósito definido são uma porta de entrada poderosa para esse estado.",
            "Escreva um parágrafo de um conto que comece com: 'Numa manhã que ninguém esperava...' Sem editar, apenas escrever.",
            "Autoestima", "✍️",
            PersonalityTrait.Openness, 1),

        new("Filme Fora da Zona",
            "Micro-desafio · Abertura",
            "Consumir narrativas de culturas diferentes expande a empatia e desafia esquemas cognitivos rígidos. É uma das formas mais acessíveis de crescimento pessoal.",
            "Assista a um filme de um país ou cultura que você nunca explorou (ex: cinema iraniano, sul-coreano, senegalês). Tente suspender o julgamento nos primeiros 20 minutos.",
            "Micro-desafio", "🎬",
            PersonalityTrait.Openness, 1),

        new("A Pergunta Criativa",
            "TCC · Abertura",
            "O pensamento criativo começa com perguntas abertas. 'E se...?' é a frase mais usada por inovadores. Treinar essa forma de pensar é acessível a qualquer pessoa.",
            "Durante o dia, enfrente um problema pequeno do cotidiano com a pergunta: 'E se eu fizesse o contrário do que estou planejando?' Observe o que surge.",
            "TCC", "💡",
            PersonalityTrait.Openness, 2),

        new("Passeio Sensorial",
            "Mindfulness · Abertura",
            "A atenção plena ao ambiente externo é uma prática de abertura. Quando paramos de processar o mundo no piloto automático, reconectamos com a riqueza do presente.",
            "Faça um 'passeio de atenção plena' de 10 minutos: sem celular, focando em 5 coisas que você vê, 4 que pode tocar, 3 que ouve, 2 que sente e 1 que cheira.",
            "Mindfulness", "🌿",
            PersonalityTrait.Openness, 1),

        new("Diário de Descobertas",
            "Psicologia Positiva · Abertura",
            "Registrar novas experiências fortalece a memória episódica e a identidade pessoal. Um diário de descobertas é uma ferramenta de crescimento usada em psicoterapia humanista.",
            "Ao final do dia, anote uma coisa nova que você aprendeu, observou ou sentiu. Não precisa ser grande — a consistência é o que transforma.",
            "Autoestima", "📔",
            PersonalityTrait.Openness, 1),
    ];

    private static readonly IReadOnlyList<DailyAdvice> _conscientiousnessAdvice =
    [
        new("A Regra dos 2 Minutos",
            "Soft Skills · Conscienciosidade",
            "David Allen (GTD) popularizou: se uma tarefa leva menos de 2 minutos, faça agora. Isso evita a acumulação de pequenas pendências que drenam energia mental e criam ansiedade difusa.",
            "Identifique 3 tarefas pequenas que você está adiando há dias. Faça todas agora, uma por vez. Note a sensação de leveza depois.",
            "Soft Skills", "⚡",
            PersonalityTrait.Conscientiousness, 1),

        new("Ritual de Início",
            "TCC · Conscienciosidade",
            "A procrastinação frequentemente vem do medo de não ser perfeito. Um 'ritual de início' — uma sequência curta de ações que sinalizam ao cérebro que é hora de trabalhar — reduz esse bloqueio.",
            "Crie seu ritual de 5 minutos: uma xícara de chá, 3 respirações profundas e 1 lista de 3 prioridades do dia. Repita amanhã.",
            "TCC", "☀️",
            PersonalityTrait.Conscientiousness, 1),

        new("Honrar os Compromissos",
            "Ética Profissional · Conscienciosidade",
            "A confiabilidade é a moeda mais valiosa das relações profissionais. Cada vez que cumprimos um compromisso, reforçamos nossa autoeficácia e a percepção que os outros têm de nós.",
            "Revise sua agenda de hoje. Existe algum compromisso pendente — uma mensagem não respondida, uma promessa esquecida? Resolva antes do fim do dia.",
            "Soft Skills", "🤝",
            PersonalityTrait.Conscientiousness, 2),

        new("Ambiente Propício",
            "TCC · Conscienciosidade",
            "O ambiente físico influencia diretamente o comportamento. A psicologia comportamental mostra que reduzir fricções no ambiente aumenta a probabilidade de ações desejadas.",
            "Organize seu espaço de trabalho ou estudo por 10 minutos. Remova distrações visuais. Um ambiente limpo reduz a carga cognitiva e aumenta o foco.",
            "TCC", "🧹",
            PersonalityTrait.Conscientiousness, 1),

        new("Metas SMART",
            "Soft Skills · Conscienciosidade",
            "Metas vagas geram progresso vago. A técnica SMART (Específica, Mensurável, Atingível, Relevante, Temporal) é usada em coaching e psicologia organizacional para aumentar a taxa de realização.",
            "Escreva uma meta que você tem em mente no formato SMART. Ex: 'Ler 20 páginas do livro X antes de dormir toda terça e quinta até o final do mês.'",
            "Soft Skills", "🎯",
            PersonalityTrait.Conscientiousness, 2),

        new("Técnica Pomodoro",
            "TCC · Conscienciosidade",
            "Trabalhar em blocos de 25 minutos com pausas programadas reduz a fadiga de decisão e combate a procrastinação. O cérebro trabalha melhor em ciclos de foco e descanso.",
            "Hoje, use um timer para trabalhar em blocos de 25 minutos em uma tarefa importante. Pause 5 minutos entre cada bloco. Faça pelo menos 3 ciclos.",
            "TCC", "⏱️",
            PersonalityTrait.Conscientiousness, 1),

        new("Autoavaliação Honesta",
            "Psicologia Positiva · Conscienciosidade",
            "A conscienciosidade inclui a capacidade de autocrítica construtiva — não destrutiva. Avaliar onde podemos melhorar, com compaixão, é diferente de nos punir por falhas.",
            "Escolha uma área da sua vida (trabalho, saúde, relacionamentos). Dê uma nota de 1 a 10 para si mesmo e escreva UMA ação concreta para subir meio ponto essa semana.",
            "Autoestima", "📊",
            PersonalityTrait.Conscientiousness, 2),

        new("Finalizar o que Começou",
            "Psicologia Positiva · Conscienciosidade",
            "O 'Efeito Zeigarnik' mostra que tarefas incompletas ocupam memória de trabalho e geram ansiedade. Finalizar algo — mesmo pequeno — libera essa carga mental.",
            "Escolha algo incompleto que você iniciou nos últimos 30 dias. Dedique 30 minutos hoje para finalizá-lo ou descartá-lo conscientemente.",
            "Autoestima", "✅",
            PersonalityTrait.Conscientiousness, 2),

        new("Etiqueta da Pontualidade",
            "Soft Skills · Conscienciosidade",
            "A pontualidade é uma forma de respeito. Em culturas corporativas, chegar no horário comunica confiabilidade, organização e consideração pelo tempo alheio — qualidades centrais da etiqueta profissional.",
            "Amanhã, planeje chegar 5 minutos antes do horário marcado em qualquer compromisso. Use esse tempo para respirar e preparar sua intenção para a reunião.",
            "Soft Skills", "🕐",
            PersonalityTrait.Conscientiousness, 1),

        new("Planejamento Semanal",
            "TCC · Conscienciosidade",
            "Reservar 30 minutos no domingo para planejar a semana reduz a ansiedade de segunda-feira e aumenta a sensação de controle — um preditor central de bem-estar psicológico.",
            "No próximo domingo, abra sua agenda e defina as 3 prioridades mais importantes da semana. Bloqueie tempo específico para cada uma.",
            "TCC", "📅",
            PersonalityTrait.Conscientiousness, 2),

        new("Cuidar do Corpo é Cuidar da Mente",
            "Psicologia Positiva · Conscienciosidade",
            "A conscienciosidade inclui autocuidado sistemático. Pesquisas mostram que pessoas com alta conscienciosidade vivem em média mais tempo — em parte pela consistência em hábitos de saúde.",
            "Identifique um hábito de saúde que você sabe que deveria ter mas ainda não tem (dormir 7h, beber água, caminhar). Comece hoje com a versão mínima: apenas 5 minutos.",
            "Autoestima", "🌱",
            PersonalityTrait.Conscientiousness, 1),

        new("A Arte do Seguimento",
            "Soft Skills · Conscienciosidade",
            "Follow-up é uma das soft skills mais subestimadas. Profissionais que acompanham conversas, e-mails e projetos proativamente são percebidos como mais confiáveis e competentes.",
            "Verifique suas mensagens e e-mails: existe algo que você prometeu responder ou verificar e não fez? Resolva agora com uma resposta breve e honesta.",
            "Soft Skills", "📬",
            PersonalityTrait.Conscientiousness, 1),
    ];

    private static readonly IReadOnlyList<DailyAdvice> _extraversionAdvice =
    [
        new("O Poder do Primeiro Passo",
            "Soft Skills · Extroversão",
            "A timidez é frequentemente confundida com introversão, mas são conceitos diferentes. A timidez envolve ansiedade social, que pode ser reduzida com exposição gradual e intencional.",
            "Hoje, seja o primeiro a cumprimentar alguém — um colega, o barista, o vizinho. Um simples 'Bom dia' com contato visual já é um passo significativo.",
            "Soft Skills", "👋",
            PersonalityTrait.Extraversion, 1),

        new("Voz na Mesa",
            "TCC · Extroversão",
            "A ansiedade de falar em grupo frequentemente vem de crenças como 'o que vou dizer não é importante'. A TCC ensina a questionar essas crenças com evidências reais.",
            "Na próxima reunião ou conversa em grupo, faça pelo menos UMA contribuição verbal — uma pergunta, uma ideia, uma observação. Sem necessidade de ser profundo.",
            "TCC", "🗣️",
            PersonalityTrait.Extraversion, 2),

        new("Autoapresentação Confiante",
            "Soft Skills · Extroversão",
            "Como você se apresenta define a primeira impressão. Pesquisas mostram que os primeiros 7 segundos de uma interação moldam percepções que duram muito tempo — e você pode treinar isso.",
            "Treine sua autoapresentação de 30 segundos: nome, o que você faz e algo que te entusiasma. Diga em voz alta na frente do espelho.",
            "Soft Skills", "🌟",
            PersonalityTrait.Extraversion, 1),

        new("Networking com Propósito",
            "Soft Skills · Extroversão",
            "Networking não é sobre coletar contatos — é sobre criar conexões genuínas. Introvertidos frequentemente criam redes mais sólidas porque focam em qualidade, não quantidade.",
            "Envie uma mensagem para alguém que você admira profissionalmente e não fala há tempo. Uma pergunta genuína sobre um projeto deles é o suficiente.",
            "Soft Skills", "🔗",
            PersonalityTrait.Extraversion, 2),

        new("A Escuta como Conexão",
            "CNV · Extroversão",
            "Paradoxalmente, as pessoas mais magnéticas socialmente não são as que mais falam — são as que mais escutam. A escuta ativa é uma forma de extroversão que não exige energia vocal.",
            "Na próxima conversa, pratique escuta ativa: mantenha contato visual, não interrompa, e ao final parafraseie o que a pessoa disse. Observe a reação.",
            "CNV", "👂",
            PersonalityTrait.Extraversion, 2),

        new("Dizer Sim Uma Vez",
            "TCC · Extroversão",
            "A evitação social reforça a ansiedade. Cada vez que aceitamos um convite social que normalmente recusaríamos, treinamos o cérebro a associar situações sociais com segurança.",
            "Aceite o próximo convite social que você normalmente recusaria. Defina um tempo mínimo (ex: 45 minutos) e permita-se sair depois se quiser.",
            "TCC", "🎉",
            PersonalityTrait.Extraversion, 2),

        new("Simpatia Genuína",
            "Soft Skills · Extroversão",
            "Simpatia não é performance — é a capacidade de criar ambientes onde as pessoas se sentem bem-vindas. Isso se aprende com pequenas ações consistentes ao longo do tempo.",
            "Hoje, faça um elogio sincero e específico a alguém: não 'você é ótimo', mas 'gostei muito da forma como você explicou aquele conceito na reunião.' Observe o impacto.",
            "Soft Skills", "😊",
            PersonalityTrait.Extraversion, 1),

        new("Expressão Corporal",
            "Soft Skills · Extroversão",
            "55% da comunicação interpessoal é não-verbal (Mehrabian). Postura aberta, sorriso genuíno e contato visual comunicam confiança e convidam à conexão.",
            "Durante o dia, observe sua postura em situações sociais. Ombros abertos, queixo levantado, expressão relaxada. Pratique por 5 minutos em cada interação.",
            "Soft Skills", "🧍",
            PersonalityTrait.Extraversion, 1),

        new("Partilha de Experiências",
            "Psicologia Positiva · Extroversão",
            "Compartilhar experiências positivas com outros (savoring) amplifica a alegria e fortalece vínculos sociais. É uma das práticas mais estudadas da psicologia positiva.",
            "Conte a alguém sobre uma experiência boa que você teve recentemente — um livro, um filme, uma viagem. Faça isso com entusiasmo genuíno.",
            "Autoestima", "✨",
            PersonalityTrait.Extraversion, 1),

        new("Liderar com Perguntas",
            "CNV · Extroversão",
            "Líderes eficazes frequentemente fazem mais perguntas do que declarações. Perguntas abertas criam espaço para o outro se expressar e posicionam você como alguém genuinamente interessado.",
            "Nas suas próximas 3 conversas, faça pelo menos 2 perguntas abertas que comecem com 'Como', 'O que' ou 'Por que'. Evite perguntas de sim/não.",
            "CNV", "❓",
            PersonalityTrait.Extraversion, 2),

        new("Energia Social Consciente",
            "Mindfulness · Extroversão",
            "Introvertidos e extrovertidos gerenciam energia social de formas diferentes. Conhecer sua própria necessidade de recarga — e respeitá-la — é autocuidado, não fraqueza.",
            "Observe hoje quanto tempo de interação social você precisa antes de sentir cansaço. Sem julgamento — apenas observe. Isso é autoconhecimento valioso.",
            "Mindfulness", "🔋",
            PersonalityTrait.Extraversion, 1),

        new("Falar em Público: Passo a Passo",
            "TCC · Extroversão",
            "O medo de falar em público é a fobia número 1 do mundo. A TCC recomenda exposição gradual: de uma pessoa, para três, para um grupo pequeno, progressivamente.",
            "Compartilhe uma ideia ou opinião hoje com um grupo de pelo menos 3 pessoas — em uma reunião, jantar ou mensagem de voz em grupo.",
            "TCC", "📢",
            PersonalityTrait.Extraversion, 3),
    ];

    private static readonly IReadOnlyList<DailyAdvice> _agreeablenessAdvice =
    [
        new("Escuta Antes de Responder",
            "CNV · Amabilidade",
            "Marshall Rosenberg ensina que a maioria dos conflitos vem de não nos sentirmos ouvidos. Antes de responder, repetir o que o outro disse mostra que você entendeu — não que você concorda.",
            "Nas suas próximas conversas, pratique a 'pausa de 3 segundos' antes de responder. Depois parafraseie: 'Se entendi bem, você está dizendo que...' Observe o que muda.",
            "CNV", "🎧",
            PersonalityTrait.Agreeableness, 1),

        new("O Presente da Validação",
            "CNV · Amabilidade",
            "Validar não significa concordar. Significa reconhecer que os sentimentos e perspectivas do outro são reais para eles. 'Entendo por que você se sente assim' é uma das frases mais poderosas da comunicação.",
            "Hoje, quando alguém expressar frustração ou preocupação, pratique validação emocional antes de oferecer soluções. Apenas escute e reconheça.",
            "CNV", "💙",
            PersonalityTrait.Agreeableness, 1),

        new("Cooperação como Força",
            "Psicologia Positiva · Amabilidade",
            "Pesquisas em psicologia organizacional mostram que equipes com alta amabilidade coletiva têm melhor desempenho em tarefas complexas que requerem colaboração e confiança.",
            "Ofereça ajuda genuína a alguém hoje — sem esperar nada em troca. Um pequeno ato de cooperação gera ondas de reciprocidade que você não consegue prever.",
            "Autoestima", "🤲",
            PersonalityTrait.Agreeableness, 1),

        new("Feedback com Compaixão",
            "CNV · Amabilidade",
            "Feedback eficaz não é crítica — é um presente embalado com cuidado. A estrutura CNV: Observação + Sentimento + Necessidade + Pedido transforma conflitos em conversas construtivas.",
            "Pense em uma crítica que você precisa dar a alguém. Reformule usando CNV: 'Quando [comportamento], eu sinto [emoção], porque preciso de [necessidade]. Você poderia [pedido]?'",
            "CNV", "💬",
            PersonalityTrait.Agreeableness, 3),

        new("Discordar com Elegância",
            "Soft Skills · Amabilidade",
            "Pessoas amáveis frequentemente evitam conflito ao custo de suas próprias necessidades (comportamento passivo). A assertividade é o equilíbrio saudável: expressar discordância com respeito e firmeza.",
            "Pratique esta frase hoje: 'Vejo de forma diferente — posso compartilhar minha perspectiva?' É amável E assertiva ao mesmo tempo.",
            "Soft Skills", "⚖️",
            PersonalityTrait.Agreeableness, 2),

        new("Gratidão Expressa",
            "Psicologia Positiva · Amabilidade",
            "Expressar gratidão específica fortalece vínculos e aumenta o bem-estar de quem dá e de quem recebe. A psicologia positiva chama isso de 'visita de gratidão' — uma das intervenções mais eficazes.",
            "Escreva uma mensagem de agradecimento a alguém que contribuiu para sua vida recentemente. Seja específico sobre o que eles fizeram e como impactou você.",
            "Autoestima", "🙏",
            PersonalityTrait.Agreeableness, 1),

        new("Empatia em Ação",
            "CNV · Amabilidade",
            "Empatia não é 'se colocar no lugar do outro' — é reconhecer que o mundo interno do outro é igualmente válido ao seu, mesmo sendo completamente diferente.",
            "Hoje, quando sentir julgamento sobre o comportamento de alguém, pare e se pergunte: 'Que necessidade não atendida pode estar por trás dessa ação?'",
            "CNV", "❤️",
            PersonalityTrait.Agreeableness, 2),

        new("O Nome das Pessoas",
            "Soft Skills · Amabilidade",
            "Dale Carnegie ensinou que o nome de uma pessoa é, para ela, o som mais doce em qualquer idioma. Usar o nome em conversas cria imediata sensação de conexão e respeito.",
            "Durante o dia, use o nome das pessoas com quem você conversa pelo menos uma vez em cada interação. Observe a diferença na qualidade da conexão.",
            "Soft Skills", "🏷️",
            PersonalityTrait.Agreeableness, 1),

        new("Limites com Amor",
            "TCC · Amabilidade",
            "Dizer 'não' de forma amorosa é uma das habilidades mais saudáveis. Pessoas com baixa amabilidade frequentemente dizem sim quando deveriam dizer não, gerando ressentimento.",
            "Pratique dizer não para um pedido que vai além das suas capacidades hoje: 'Não consigo fazer isso agora, mas posso ajudar com [alternativa].'",
            "TCC", "🛑",
            PersonalityTrait.Agreeableness, 2),

        new("Ato de Bondade Anônimo",
            "Psicologia Positiva · Amabilidade",
            "A pesquisa de Sonja Lyubomirsky mostra que praticar 5 atos de bondade em um único dia aumenta significativamente o bem-estar subjetivo — especialmente quando são variados e intencionais.",
            "Faça um ato de bondade anônimo hoje — deixar uma nota positiva, pagar o café da próxima pessoa, ou ajudar alguém sem que saibam que foi você.",
            "Autoestima", "🎁",
            PersonalityTrait.Agreeableness, 1),

        new("Conflito como Informação",
            "TCC · Amabilidade",
            "Conflitos não são problemas — são informações sobre necessidades não atendidas. Ao invés de evitar ou escalar um conflito, usar curiosidade transforma tensão em entendimento.",
            "Pense em um conflito atual. Em vez de 'quem está certo', pergunte: 'O que cada um de nós precisa que ainda não está sendo atendido nessa situação?'",
            "TCC", "🔍",
            PersonalityTrait.Agreeableness, 3),

        new("Celebrar os Outros",
            "Soft Skills · Amabilidade",
            "Celebrar genuinamente as conquistas de outros — sem inveja ou competição — é sinal de alta maturidade emocional e cria ambientes de alta confiança.",
            "Quando alguém compartilhar uma conquista com você hoje, celebre com entusiasmo genuíno. Pergunte sobre o processo, não apenas o resultado.",
            "Soft Skills", "🎊",
            PersonalityTrait.Agreeableness, 1),
    ];

    private static readonly IReadOnlyList<DailyAdvice> _neuroticismAdvice =
    [
        new("Respiração 4-7-8",
            "Mindfulness · Regulação Emocional",
            "A técnica 4-7-8 (Dr. Andrew Weil) ativa o sistema nervoso parassimpático em segundos, reduzindo cortisol e a resposta de luta-ou-fuga. É uma âncora de urgência para momentos de ansiedade alta.",
            "Inspire por 4 segundos, segure por 7, expire lentamente por 8. Repita 4 vezes. Faça isso agora mesmo, e sempre que sentir ansiedade surgindo.",
            "Mindfulness", "🌬️",
            PersonalityTrait.Neuroticism, 1),

        new("O Observador Interno",
            "Mindfulness · Regulação Emocional",
            "A técnica de 'defusão cognitiva' da ACT (Acceptance and Commitment Therapy) ensina a observar pensamentos sem ser controlado por eles. Você não é seus pensamentos — você é quem os observa.",
            "Quando um pensamento ansioso surgir, pratique: 'Estou tendo o pensamento de que...' em vez de 'É verdade que...'. Observe como isso cria distância psicológica.",
            "TCC", "👁️",
            PersonalityTrait.Neuroticism, 2),

        new("Ancoragem nos 5 Sentidos",
            "Mindfulness · Regulação Emocional",
            "A técnica 5-4-3-2-1 interrompe o ciclo de ruminação trazendo a atenção para o presente. É usada em protocolos clínicos para ansiedade e é eficaz em menos de 2 minutos.",
            "Agora: identifique 5 coisas que vê, 4 que pode tocar, 3 que ouve, 2 que cheira, 1 que sente no gosto. Isso reseta o sistema nervoso para o momento presente.",
            "Mindfulness", "⚓",
            PersonalityTrait.Neuroticism, 1),

        new("Reframe Cognitivo",
            "TCC · Regulação Emocional",
            "A TCC mostra que não são os eventos que causam emoções, mas a interpretação que fazemos deles (ABC de Ellis). Questionar pensamentos automáticos negativos é a base da mudança emocional.",
            "Quando um pensamento negativo surgir, pergunte: '1. Isso é fato ou interpretação? 2. Qual evidência existe contra esse pensamento? 3. O que eu diria a um amigo que pensasse assim?'",
            "TCC", "🔄",
            PersonalityTrait.Neuroticism, 2),

        new("Journaling Emocional",
            "TCC · Regulação Emocional",
            "Escrever sobre emoções (journaling expressivo) reduz a ativação da amígdala e aumenta a regulação emocional. James Pennebaker documentou seus benefícios em décadas de pesquisa.",
            "Escreva por 10 minutos sobre o que está te preocupando. Sem filtro, sem edição. Depois leia e identifique: qual é a emoção central? E qual necessidade está por trás dela?",
            "TCC", "📓",
            PersonalityTrait.Neuroticism, 1),

        new("Auto-compaixão (não autocrítica)",
            "Psicologia Positiva · Regulação Emocional",
            "Kristin Neff demonstrou que auto-compaixão — tratar-se com a gentileza que daria a um amigo — é mais eficaz para resiliência do que autoestima inflada. Autocrítica aumenta ansiedade, não desempenho.",
            "Quando cometer um erro hoje, pratique a frase de auto-compaixão: 'Errar é humano. Estou aprendendo. O que eu pode fazer diferente é...' em vez de 'Que idiota, não devia ter feito isso.'",
            "Autoestima", "🤗",
            PersonalityTrait.Neuroticism, 2),

        new("Movimento Anti-ansiedade",
            "Psicologia Positiva · Regulação Emocional",
            "30 minutos de exercício moderado têm efeito ansiolítico equivalente a benzodiazepínicos de baixa dose, sem efeitos colaterais. O movimento é a intervenção mais subestimada para saúde mental.",
            "Faça 20-30 minutos de movimento hoje — caminhada, dança, yoga, ciclismo. Foco na respiração, não no desempenho. Observe como se sente antes e depois.",
            "Autoestima", "🏃",
            PersonalityTrait.Neuroticism, 1),

        new("Limitar o Tempo de Preocupação",
            "TCC · Regulação Emocional",
            "A técnica de 'worry time' (horário programado para preocupações) é validada em protocolos de TCC para ansiedade generalizada. Ao invés de lutar contra preocupações, você as agenda — e elas perdem força.",
            "Defina 15 minutos hoje (não perto de dormir) como seu 'horário de preocupação'. Durante o dia, quando surgir uma preocupação, anote e diga: 'Vou pensar sobre isso às [hora].'",
            "TCC", "📋",
            PersonalityTrait.Neuroticism, 2),

        new("Gratidão como Antídoto",
            "Psicologia Positiva · Regulação Emocional",
            "Gratidão e ansiedade são estados mentais difíceis de coexistir. Praticar gratidão específica e cotidiana muda literalmente os padrões de ativação neural, aumentando o afeto positivo.",
            "Antes de dormir, escreva 3 coisas específicas pelas quais você é grato hoje. Não genéricas — específicas: 'Sou grato pela conversa que tive com X às 15h porque...'",
            "Autoestima", "🌟",
            PersonalityTrait.Neuroticism, 1),

        new("Higiene do Sono",
            "Soft Skills · Regulação Emocional",
            "Privação de sono amplifica a reatividade emocional em até 60% (Walker, 2017). Cuidar do sono não é luxo — é a base sobre a qual toda regulação emocional é construída.",
            "Esta noite: sem telas 1h antes de dormir, temperatura do quarto entre 18-20°C, quarto escuro. Experimente por 3 dias e observe a diferença na sua regulação emocional diurna.",
            "Soft Skills", "🌙",
            PersonalityTrait.Neuroticism, 1),

        new("Exposição Gradual",
            "TCC · Regulação Emocional",
            "Evitar situações que geram ansiedade mantém e reforça a ansiedade (ciclo de manutenção). A TCC usa exposição gradual: enfrentar o medo em doses progressivamente maiores até ele diminuir.",
            "Identifique uma situação que você evita por ansiedade. Escreva 5 passos em ordem crescente de dificuldade para se aproximar dela. Dê o passo 1 hoje.",
            "TCC", "🪜",
            PersonalityTrait.Neuroticism, 3),

        new("Música e Regulação",
            "Mindfulness · Regulação Emocional",
            "A música tem poder comprovado de regulação emocional — ativa o sistema límbico e libera dopamina. Criar uma playlist 'âncora' de calma é uma ferramenta terapêutica simples e poderosa.",
            "Crie uma playlist de 10 músicas que te trazem calma ou alegria genuína. Use-a como âncora emocional nos próximos 7 dias sempre que sentir tensão.",
            "Mindfulness", "🎶",
            PersonalityTrait.Neuroticism, 1),
    ];

    // ══════════════════════════════════════════════════
    // IMPLEMENTAÇÃO DA INTERFACE
    // ══════════════════════════════════════════════════

    public PersonalityTrait GetFocusTrait(PersonalityResultSummary scores)
    {
        // Neuroticismo alto é prioridade clínica
        if (scores.NeuroticismScore > 65)
            return PersonalityTrait.Neuroticism;

        // Caso contrário: traço com menor score
        var traits = new[]
        {
            (PersonalityTrait.Openness,           scores.OpennessScore),
            (PersonalityTrait.Conscientiousness,  scores.ConscientiousnessScore),
            (PersonalityTrait.Extraversion,       scores.ExtraversionScore),
            (PersonalityTrait.Agreeableness,      scores.AgreeablenessScore),
            (PersonalityTrait.Neuroticism,        scores.NeuroticismScore),
        };

        return traits.OrderBy(t => t.Item2).First().Item1;
    }

    public DailyAdvice GetTodayAdvice(PersonalityResultSummary scores)
    {
        var focusTrait = GetFocusTrait(scores);
        var pool       = GetPoolForTrait(focusTrait);

        // Rotação diária determinística: mesmo usuário → mesma mensagem no mesmo dia
        int index = DateTime.Today.DayOfYear % pool.Count;
        return pool[index];
    }

    public IReadOnlyList<DailyAdvice> GetAdviceForTrait(PersonalityTrait trait, int count = 5)
    {
        var pool = GetPoolForTrait(trait);
        return pool.Take(Math.Min(count, pool.Count)).ToList().AsReadOnly();
    }

    private static IReadOnlyList<DailyAdvice> GetPoolForTrait(PersonalityTrait trait) => trait switch
    {
        PersonalityTrait.Openness          => _opennessAdvice,
        PersonalityTrait.Conscientiousness => _conscientiousnessAdvice,
        PersonalityTrait.Extraversion      => _extraversionAdvice,
        PersonalityTrait.Agreeableness     => _agreeablenessAdvice,
        PersonalityTrait.Neuroticism       => _neuroticismAdvice,
        _                                  => _opennessAdvice
    };
}
