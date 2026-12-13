// Cardápio do Lincoln Bar e Cozinha (Filial Vieira), copiado do cardápio online em 06/12/2026.
// Desde 13/12/2026 o site mostra só os 9 hambúrgueres feitos por foto (modelos/foto-NN.glb, de fotos-3d/novos/NN-limpo.glb).
// Para mudar preço ou descrição, edite aqui. "modelo" é o arquivo em modelos/<modelo>.glb (e .usdz para o iPhone).
window.LOJA = {
  nome: "Lincoln Bar e Cozinha",
  filial: "Filial Vieira",
  horario: "Aberto até 22h30",
  pedidoMin: "Pedido mín. R$ 25,00",
  logo: "https://client-assets.anota.ai/establishment-logos/6697a393e587c80019e3776d1789652544747blob",
  pedir: "https://pedido.anota.ai/loja/lincoln-bar-e-cozinha-filial-vieira-1?f=msa"
};

window.CATEGORIAS = [
  { id: "hamburgueres", nome: "Hambúrgueres artesanais", curto: "Artesanais" }
];

window.MAIS_PEDIDOS = ["abraham-lincoln", "lincoln-classico", "abraham-lincoln-duplo", "franklin-roosevelt", "essencial", "john-kennedy", "james-garfield", "chicken-bacon", "lincoln-bbq"];

window.ITENS = [
  { id: "abraham-lincoln", cat: "hamburgueres", nome: "Abraham Lincoln", sub: "Bacon e cebola caramelizada", preco: 33.90, modelo: "foto-08",
    desc: "Pão macio, hambúrguer artesanal bovino de 160 g, muçarela derretida, bacon crocante, cebola caramelizada, alface americana e tomate. Uma combinação suculenta, defumada e levemente adocicada." },
  { id: "lincoln-classico", cat: "hamburgueres", nome: "Lincoln Clássico", sub: "Bacon e maionese defumada", preco: 34.90, modelo: "foto-07",
    desc: "Pão macio, hambúrguer artesanal bovino de 160 g, bacon crocante e maionese defumada. Um clássico suculento, com sabor marcante e defumado." },
  { id: "abraham-lincoln-duplo", cat: "hamburgueres", nome: "Abraham Lincoln Duplo", sub: "320 g de carne", preco: 46.90, modelo: "foto-01",
    desc: "Pão macio, dois hambúrgueres artesanais bovinos de 160 g, totalizando 320 g de carne, muçarela derretida, bacon crocante, cebola caramelizada, alface americana e tomate. Um lanche generoso para quem está com muita fome." },
  { id: "franklin-roosevelt", cat: "hamburgueres", nome: "Franklin Roosevelt", sub: "Bacon e geleia de pimenta", preco: 34.90, modelo: "foto-13",
    desc: "Pão macio, hambúrguer artesanal bovino de 160 g, cheddar derretido, bacon crocante, rúcula, cebola crispy e geleia de pimenta. Uma combinação equilibrada entre o defumado, o crocante e o agridoce." },
  { id: "essencial", cat: "hamburgueres", nome: "Pão, Carne e Queijo", sub: "O essencial", preco: 23.90, modelo: "foto-06",
    desc: "Pão macio, hambúrguer artesanal bovino de 160 g e cheddar derretido. O essencial bem-feito: pão, carne suculenta e queijo." },
  { id: "john-kennedy", cat: "hamburgueres", nome: "John Kennedy", sub: "Duplo bacon e muçarela", preco: 35.90, modelo: "foto-12",
    desc: "Pão macio, hambúrguer artesanal bovino de 160 g, muçarela em dobro e bacon crocante em dobro. Uma combinação generosa, cremosa e cheia de sabor." },
  { id: "james-garfield", cat: "hamburgueres", nome: "James Garfield", sub: "Frango crispy", preco: 39.90, modelo: "foto-15",
    desc: "Pão brioche super macio, hambúrguer de frango crispy de 150 g, creme de cheddar, alface, tomate e cebola crispy." },
  { id: "chicken-bacon", cat: "hamburgueres", nome: "Chicken Bacon", sub: "Frango, muçarela e maionese de bacon", preco: 34.90, modelo: "foto-11",
    desc: "Pão brioche macio, hambúrguer artesanal de frango de 160 g, queijo muçarela derretido, fatias de bacon crocante, cebola-roxa e maionese de bacon." },
  { id: "lincoln-bbq", cat: "hamburgueres", nome: "Lincoln BBQ", sub: "Bacon e pepino agridoce", preco: 33.90, modelo: "foto-02",
    desc: "Pão macio, hambúrguer artesanal bovino de 160 g, muçarela derretida, bacon crocante, alface americana, pepino agridoce em fatias e molho BBQ." }
];
