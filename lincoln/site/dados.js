// Cardápio do Lincoln Bar e Cozinha (Filial Vieira), copiado do cardápio online em 06/12/2026.
// Para mudar preço ou descrição, edite aqui. "modelo" é o arquivo em modelos/<modelo>.glb.
window.LOJA = {
  nome: "Lincoln Bar e Cozinha",
  filial: "Filial Vieira",
  horario: "Aberto até 22h30",
  pedidoMin: "Pedido mín. R$ 25,00",
  logo: "https://client-assets.anota.ai/establishment-logos/6697a393e587c80019e3776d1789652544747blob",
  pedir: "https://pedido.anota.ai/loja/lincoln-bar-e-cozinha-filial-vieira-1?f=msa"
};

window.CATEGORIAS = [
  { id: "hamburgueres", nome: "Hambúrgueres artesanais", curto: "Artesanais" },
  { id: "smash", nome: "Smash burgers", curto: "Smash" },
  { id: "porcoes", nome: "Porções", curto: "Porções" },
  { id: "kids", nome: "Menu Kids", curto: "Kids" },
  { id: "adicionais", nome: "Adicionais", curto: "Molhos" },
  { id: "bebidas", nome: "Bebidas sem álcool", curto: "Bebidas" },
  { id: "cervejas", nome: "Cervejas e bebidas alcoólicas", curto: "Cervejas" },
  { id: "doces", nome: "Que tal um docinho?", curto: "Doces" }
];

window.MAIS_PEDIDOS = ["abraham-lincoln", "lincoln-classico", "abraham-lincoln-duplo", "franklin-roosevelt", "essencial"];

window.ITENS = [
  // ---------- Hambúrgueres artesanais ----------
  { id: "abraham-lincoln", cat: "hamburgueres", nome: "Abraham Lincoln", sub: "Bacon e cebola caramelizada", preco: 33.90, modelo: "lanche-foto", // TESTE: lanche feito a partir de fotos (modelo original: "abraham-lincoln")
    desc: "Pão macio, hambúrguer artesanal bovino de 160 g, muçarela derretida, bacon crocante, cebola caramelizada, alface americana e tomate. Uma combinação suculenta, defumada e levemente adocicada." },
  { id: "abraham-lincoln-duplo", cat: "hamburgueres", nome: "Abraham Lincoln Duplo", sub: "320 g de carne", preco: 46.90, modelo: "lanche-kiri", // TESTE: lanche feito a partir de fotos no KIRI (modelo original: "abraham-lincoln-duplo")
    desc: "Pão macio, dois hambúrgueres artesanais bovinos de 160 g, totalizando 320 g de carne, muçarela derretida, bacon crocante, cebola caramelizada, alface americana e tomate. Um lanche generoso para quem está com muita fome." },
  { id: "james-garfield", cat: "hamburgueres", nome: "James Garfield", sub: "Frango crispy", preco: 39.90, modelo: "lanche-video", // TESTE: lanche feito a partir de vídeo (modelo original: "james-garfield")
    desc: "Pão brioche super macio, hambúrguer de frango crispy de 150 g, creme de cheddar, alface, tomate e cebola crispy." },
  { id: "thomas-jefferson", cat: "hamburgueres", nome: "Thomas Jefferson", sub: "Muçarela crispy", preco: 40.90, modelo: "lanche-3dgs", // TESTE: KIRI 3DGS em malha (modelo original: "thomas-jefferson")
    desc: "Pão brioche, hambúrguer artesanal bovino de 160 g e muçarela crispy empanada de 100 g, dourada por fora e cremosa por dentro." },
  { id: "richard-nixon", cat: "hamburgueres", nome: "Richard Nixon", sub: "Hambúrguer de cordeiro", preco: 34.90, modelo: "richard-nixon",
    desc: "Pão macio, hambúrguer artesanal de cordeiro de 160 g, muçarela derretida, alface americana, tomate, cebola chapeada e molho da casa." },
  { id: "lincoln-gold", cat: "hamburgueres", nome: "Lincoln Gold", sub: "Gorgonzola e bacon caramelizado", preco: 37.90, modelo: "lincoln-gold",
    desc: "Pão macio, hambúrguer artesanal de costela de 160 g, queijo gorgonzola, bacon caramelizado, cebola crocante, alface e tomate. Uma combinação intensa, crocante e marcante." },
  { id: "john-adams", cat: "hamburgueres", nome: "John Adams", sub: "Vegetariano", preco: 35.90, modelo: "john-adams", tags: ["vegetariano"],
    desc: "Pão macio, hambúrguer vegetariano de proteína de soja de 140 g, cheddar derretido, alface americana e complementos da casa." },
  { id: "john-kennedy", cat: "hamburgueres", nome: "John Kennedy", sub: "Duplo bacon e muçarela", preco: 35.90, modelo: "john-kennedy",
    desc: "Pão macio, hambúrguer artesanal bovino de 160 g, muçarela em dobro e bacon crocante em dobro. Uma combinação generosa, cremosa e cheia de sabor." },
  { id: "barack-obama", cat: "hamburgueres", nome: "Barack Obama", sub: "Linguiça Blumenau, bacon e cebola caramelizada", preco: 34.90, modelo: "barack-obama",
    desc: "Pão macio, hambúrguer artesanal bovino de 160 g, linguiça Blumenau, bacon crocante e cebola caramelizada. Uma combinação marcante, com sabores defumados e levemente adocicados." },
  { id: "franklin-roosevelt", cat: "hamburgueres", nome: "Franklin Roosevelt", sub: "Bacon e geleia de pimenta", preco: 34.90, modelo: "franklin-roosevelt",
    desc: "Pão macio, hambúrguer artesanal bovino de 160 g, cheddar derretido, bacon crocante, rúcula, cebola crispy e geleia de pimenta. Uma combinação equilibrada entre o defumado, o crocante e o agridoce." },
  { id: "chicken-bacon", cat: "hamburgueres", nome: "Chicken Bacon", sub: "Frango, muçarela e maionese de bacon", preco: 34.90, modelo: "chicken-bacon",
    desc: "Pão brioche macio, hambúrguer artesanal de frango de 160 g, queijo muçarela derretido, fatias de bacon crocante, cebola-roxa e maionese de bacon." },
  { id: "joe-biden", cat: "hamburgueres", nome: "Joe Biden", sub: "Ovo, bacon e mostarda com mel", preco: 34.90, modelo: "joe-biden",
    desc: "Pão macio, hambúrguer artesanal bovino de 160 g, ovo chapeado, cheddar derretido, bacon crocante e molho de mostarda com mel." },
  { id: "lincoln-classico", cat: "hamburgueres", nome: "Lincoln Clássico", sub: "Bacon e maionese defumada", preco: 34.90, modelo: "lincoln-classico",
    desc: "Pão macio, hambúrguer artesanal bovino de 160 g, bacon crocante e maionese defumada. Um clássico suculento, com sabor marcante e defumado." },
  { id: "lincoln-bbq", cat: "hamburgueres", nome: "Lincoln BBQ", sub: "Bacon e pepino agridoce", preco: 33.90, modelo: "lincoln-bbq",
    desc: "Pão macio, hambúrguer artesanal bovino de 160 g, muçarela derretida, bacon crocante, alface americana, pepino agridoce em fatias e molho BBQ." },
  { id: "donald-trump", cat: "hamburgueres", nome: "Donald Trump", sub: "Cheddar, anéis de cebola e BBQ", preco: 33.90, modelo: "donald-trump",
    desc: "Pão macio, hambúrguer artesanal bovino de 160 g, cheddar cremoso, anéis de cebola crocantes e molho BBQ. Uma combinação encorpada, crocante e defumada." },
  { id: "george-washington", cat: "hamburgueres", nome: "George Washington", sub: "Cheddar e farofa de bacon", preco: 33.90, modelo: "george-washington",
    desc: "Hambúrguer artesanal bovino com cheddar e farofa de bacon." },
  { id: "bill-clinton", cat: "hamburgueres", nome: "Bill Clinton", sub: "Frango e cebola caramelizada", preco: 29.90, modelo: "bill-clinton",
    desc: "Pão macio, hambúrguer artesanal de frango de 160 g, muçarela derretida, cebola caramelizada, alface americana e tomate." },
  { id: "lincoln-american", cat: "hamburgueres", nome: "Lincoln American", sub: "Cheddar, alface e tomate", preco: 25.90, modelo: "lincoln-american",
    desc: "Pão macio, hambúrguer artesanal bovino de 160 g, cheddar derretido, alface americana e tomate. Uma opção clássica, suculenta e sem complicação." },
  { id: "essencial", cat: "hamburgueres", nome: "Pão, Carne e Queijo", sub: "O essencial", preco: 23.90, modelo: "essencial",
    desc: "Pão macio, hambúrguer artesanal bovino de 160 g e cheddar derretido. O essencial bem-feito: pão, carne suculenta e queijo." },

  // ---------- Smash ----------
  { id: "smash", cat: "smash", nome: "Smash", sub: "Cheddar e maionese Lincoln",
    desc: "Pão macio, hambúrguer(es) bovino(s) de 100 g cada, preparados na chapa com manteiga, cheddar derretido e maionese Lincoln.",
    variantes: [ { rotulo: "Single · 1 carne", preco: 23.00, modelo: "smash-single" }, { rotulo: "Double · 2 carnes", preco: 29.00, modelo: "smash-double" }, { rotulo: "Triplo · 3 carnes", preco: 35.00, modelo: "smash-triplo" } ] },
  { id: "smash-salada", cat: "smash", nome: "Smash Salada", sub: "Com alface, tomate e cebola roxa",
    desc: "Pão macio, hambúrguer(es) bovino(s) de 100 g cada, preparados na chapa com manteiga, cheddar derretido, alface americana, tomate, cebola roxa e maionese Lincoln.",
    variantes: [ { rotulo: "Single · 1 carne", preco: 23.00, modelo: "smash-salada-single" }, { rotulo: "Double · 2 carnes", preco: 29.00, modelo: "smash-salada-double" }, { rotulo: "Triplo · 3 carnes", preco: 35.00, modelo: "smash-salada-triplo" } ] },
  { id: "smash-american", cat: "smash", nome: "Smash American", sub: "Com bacon e ovo chapeado",
    desc: "Pão macio, hambúrguer(es) bovino(s) de 100 g cada, preparados na chapa com manteiga, bacon crocante, ovo chapeado, cheddar derretido e maionese Lincoln.",
    variantes: [ { rotulo: "Single · 1 carne", preco: 26.00, modelo: "smash-american-single" }, { rotulo: "Double · 2 carnes", preco: 32.00, modelo: "smash-american-double" }, { rotulo: "Triplo · 3 carnes", preco: 38.00, modelo: "smash-american-triplo" } ] },

  // ---------- Porções ----------
  { id: "salada-caesar", cat: "porcoes", nome: "Salada com molho Caesar", sub: "Novidade", preco: 37.00, modelo: "salada-caesar", tags: ["novo"],
    desc: "Mix de folhas frescas, cenoura ralada, cebola roxa fina, peito de frango macio grelhado, torrada crocante e molho caesar cremoso, em uma combinação leve, fresca e cheia de textura." },
  { id: "fritas-cheddar-bacon", cat: "porcoes", nome: "Fritas com cheddar e bacon", sub: "Batata palito",
    desc: "Batatas fritas palito crocantes, cobertas com cheddar cremoso e bacon crocante. No delivery, o creme de cheddar vai separado: aqueça em banho-maria ou por 3 minutos no micro-ondas e misture.",
    variantes: [ { rotulo: "500 g", preco: 45.00, modelo: "fritas-cheddar-bacon-500" }, { rotulo: "1 kg", preco: 70.00, modelo: "fritas-cheddar-bacon-1kg" } ] },
  { id: "fritas-bacon", cat: "porcoes", nome: "Fritas palito com bacon", sub: "Acompanha maionese Lincoln",
    desc: "Batatas fritas palito cobertas com bacon crocante. Acompanha maionese Lincoln.",
    variantes: [ { rotulo: "500 g", preco: 40.00, modelo: "fritas-bacon-500" }, { rotulo: "1 kg", preco: 60.00, modelo: "fritas-bacon-1kg" } ] },
  { id: "fritas", cat: "porcoes", nome: "Fritas palito", sub: "Douradas e crocantes",
    desc: "Batatas fritas palito, douradas e crocantes por fora e macias por dentro. Acompanha maionese Lincoln.",
    variantes: [ { rotulo: "500 g", preco: 30.00, modelo: "fritas-500" }, { rotulo: "1 kg", preco: 47.00, modelo: "fritas-1kg" } ] },
  { id: "rusticas", cat: "porcoes", nome: "Fritas rústicas", sub: "Com ervas e especiarias",
    desc: "Batatas rústicas, douradas por fora, macias por dentro e temperadas com ervas e especiarias. Acompanha maionese Lincoln.",
    variantes: [ { rotulo: "500 g", preco: 30.00, modelo: "rusticas-500" }, { rotulo: "1 kg", preco: 47.00, modelo: "rusticas-1kg" } ] },
  { id: "rusticas-bacon", cat: "porcoes", nome: "Fritas rústicas com bacon", sub: "Temperadas e com bacon",
    desc: "Batatas rústicas temperadas e cobertas com bacon crocante. Acompanha maionese Lincoln.",
    variantes: [ { rotulo: "500 g", preco: 40.00, modelo: "rusticas-bacon-500" }, { rotulo: "1 kg", preco: 60.00, modelo: "rusticas-bacon-1kg" } ] },
  { id: "aneis-cebola", cat: "porcoes", nome: "Anéis de cebola", sub: "450 g", preco: 30.00, modelo: "aneis-cebola-450",
    desc: "450 g de anéis de cebola empanados, dourados e crocantes. Acompanha maionese Lincoln." },
  { id: "tilapia", cat: "porcoes", nome: "Iscas de tilápia", sub: "Empanadas e crocantes",
    desc: "Iscas de tilápia empanadas e fritas até ficarem douradas e crocantes, com maionese Lincoln. Porção pesada antes do preparo.",
    variantes: [ { rotulo: "500 g", preco: 55.00, modelo: "tilapia-500" }, { rotulo: "1 kg com fritas", preco: 70.00, modelo: "tilapia-fritas-1kg", desc: "500 g de iscas de tilápia empanadas e 500 g de batatas fritas, acompanhadas de maionese Lincoln. Ideal para compartilhar. Porções pesadas antes do preparo." } ] },
  { id: "frango-passarinho", cat: "porcoes", nome: "Frango a passarinho", sub: "1 kg", preco: 40.00, modelo: "frango-passarinho-1kg",
    desc: "Pedaços de frango bem temperados, fritos até ficarem dourados, crocantes e suculentos. Pesado antes da fritura." },
  { id: "panceta", cat: "porcoes", nome: "Panceta suína", sub: "500 g", preco: 30.00, modelo: "panceta-500",
    desc: "Panceta suína em cubos, frita até ficar dourada e crocante por fora e macia por dentro. Acompanha limão." },

  // ---------- Kids ----------
  { id: "combo-kids", cat: "kids", nome: "Combo Lincoln Kids", sub: "Lanche, fritas smile, suco e Danoninho", preco: 32.90, modelo: "combo-kids",
    nota3d: "O 3D mostra o hambúrguer e as batatas smile. O suco e o Danoninho também vêm no combo.",
    desc: "Hambúrguer infantil de 160 g no pão macio, com carne bovina e cheddar derretido. Acompanha fritas smiles, suco Kapo de 200 ml e Danoninho." },
  { id: "batata-smile", cat: "kids", nome: "Batata smile", sub: "250 g", preco: 19.90, modelo: "batata-smile-250",
    desc: "Batatinhas em formato de rostinho sorridente, douradas e crocantes por fora e macias por dentro." },
  { id: "batata-palito-infantil", cat: "kids", nome: "Batata palito infantil", sub: "250 g", preco: 19.90, modelo: "batata-palito-infantil-250",
    desc: "Porção infantil de batatas palito, douradas e crocantes por fora e macias por dentro." },
  { id: "kapo-abacaxi", cat: "kids", nome: "Suco Kapo abacaxi", sub: "200 ml", preco: 6.00 },
  { id: "kapo-uva", cat: "kids", nome: "Suco Kapo uva", sub: "200 ml", preco: 6.00 },
  { id: "kapo-morango", cat: "kids", nome: "Suco Kapo morango", sub: "200 ml", preco: 6.00 },

  // ---------- Adicionais ----------
  { id: "maionese-lincoln-50", cat: "adicionais", nome: "Maionese Lincoln", sub: "50 ml · verde artesanal, com ervas", preco: 3.00, obs: "Venda só junto com lanches ou porções." },
  { id: "maionese-lincoln-100", cat: "adicionais", nome: "Maionese Lincoln", sub: "100 ml · verde artesanal, com ervas", preco: 5.00, obs: "Venda só junto com lanches ou porções." },
  { id: "maionese-bacon-50", cat: "adicionais", nome: "Maionese de bacon", sub: "50 ml", preco: 4.00 },
  { id: "maionese-bacon-100", cat: "adicionais", nome: "Maionese de bacon", sub: "100 ml", preco: 7.00 },
  { id: "molho-bbq", cat: "adicionais", nome: "Molho BBQ", sub: "50 ml · encorpado e defumado", preco: 3.00 },

  // ---------- Bebidas ----------
  { id: "coca-2l", cat: "bebidas", nome: "Coca-Cola Original", sub: "2 L", preco: 20.00 },
  { id: "coca-zero-2l", cat: "bebidas", nome: "Coca-Cola Zero", sub: "2 L", preco: 20.00 },
  { id: "guarana-2l", cat: "bebidas", nome: "Guaraná Antarctica", sub: "2 L", preco: 18.00 },
  { id: "coca-600", cat: "bebidas", nome: "Coca-Cola Original", sub: "600 ml", preco: 11.00 },
  { id: "coca-zero-600", cat: "bebidas", nome: "Coca-Cola Zero", sub: "600 ml", preco: 11.00 },
  { id: "guarana-600", cat: "bebidas", nome: "Guaraná Antarctica", sub: "600 ml", preco: 11.00 },
  { id: "coca-lata", cat: "bebidas", nome: "Coca-Cola Original", sub: "Lata 310 ml", preco: 8.00 },
  { id: "coca-zero-lata", cat: "bebidas", nome: "Coca-Cola Zero", sub: "Lata 310 ml", preco: 8.00 },
  { id: "guarana-lata", cat: "bebidas", nome: "Guaraná Antarctica", sub: "Lata 310 ml", preco: 8.00 },
  { id: "fanta-uva", cat: "bebidas", nome: "Fanta Uva", sub: "Lata 350 ml", preco: 8.00 },
  { id: "sprite", cat: "bebidas", nome: "Sprite", sub: "Lata 350 ml", preco: 8.00 },
  { id: "schweppes", cat: "bebidas", nome: "Schweppes Citrus", sub: "Lata 350 ml", preco: 8.00 },
  { id: "tonica", cat: "bebidas", nome: "Água tônica Antarctica", sub: "Lata 350 ml", preco: 8.00 },
  { id: "agua-gas", cat: "bebidas", nome: "Água mineral com gás", sub: "500 ml", preco: 5.00 },
  { id: "agua", cat: "bebidas", nome: "Água mineral sem gás", sub: "500 ml", preco: 5.00 },
  { id: "red-bull", cat: "bebidas", nome: "Energético Red Bull", sub: "Lata 250 ml", preco: 15.00 },

  // ---------- Cervejas ----------
  { id: "heineken", cat: "cervejas", nome: "Heineken", sub: "330 ml", preco: 13.00, obs: "+18" },
  { id: "corona", cat: "cervejas", nome: "Corona Extra", sub: "330 ml", preco: 13.00, obs: "+18" },
  { id: "heineken-zero", cat: "cervejas", nome: "Heineken 0.0", sub: "330 ml · sem álcool", preco: 13.00 },
  { id: "chopp-vinho", cat: "cervejas", nome: "Chopp de vinho Draft", sub: "600 ml", preco: 18.00, obs: "+18" },

  // ---------- Doces ----------
  { id: "alfajor", cat: "doces", nome: "Alfajor de chocolate", sub: "Com doce de leite", preco: 9.00 },
  { id: "snickers", cat: "doces", nome: "Snickers Original", sub: "45 g", preco: 6.00 },
  { id: "snickers-branco", cat: "doces", nome: "Snickers Branco", sub: "42 g", preco: 6.00 }
];
