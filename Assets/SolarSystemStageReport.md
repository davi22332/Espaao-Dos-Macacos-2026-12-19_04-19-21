# Relatorio da Etapa 1 - Sistema Solar

## Projeto
- Projeto Unity: D:\Projetos de jogos\Espaçao Dos Macacos
- Cena principal: Assets/Scenes/SampleScene.unity
- Script principal: Assets/Scripts/SolarSystemStage.cs
- Texturas: Assets/Resources/SolarSystem/Textures

## Implementado
- Sol central com iluminação própria.
- Mercurio, Venus, Terra, Lua, Marte, Jupiter e Saturno. Urano, Netuno, Plutao, Ceres e Makemake foram removidos; Saturno e o corpo mais distante da cena.
- Orbitas com periodos proporcionais aos periodos reais.
- Rotacao dos corpos em escala visual.
- Aneis de Saturno gerados em malha propria com a textura fornecida, inclinacao axial de 26,73 graus e transparencia.
- Nuvens da Terra em esfera transparente separada.
- Fundo panoramico usando 8k_stars_milky_way.jpg para representar o universo.
- Avanço de tempo com pausa e fatores 1x a 100.000x.
- Clique em corpos para abrir o painel de informações.
- Controle por clique direito para girar a câmera e scroll para aproximar ou afastar.
- Botao para centralizar novamente no sistema.
- Escala visual comprimida no estilo dos simuladores espaciais tipo KSP.

## Texturas aplicadas
- Sol: 2k_sun.jpg
- Fundo: 8k_stars_milky_way.jpg (skybox panoramico; importacao mantida no limite configurado de 2K)
- Mercurio: 2k_mercury.jpg
- Venus: 2k_venus_atmosphere.jpg
- Terra: 2k_earth_daymap.jpg
- Nuvens da Terra: 2k_earth_clouds.jpg
- Lua: 2k_moon.jpg
- Marte: 2k_mars.jpg
- Jupiter: 2k_jupiter.jpg
- Saturno: 2k_saturn.jpg
- Aneis: 2k_saturn_ring_alpha.png
- Texturas dos corpos removidos permanecem no projeto, mas nao sao aplicadas a objetos da cena.
- 8k_stars_milky_way.jpg e aplicada como fundo panoramico; sua importacao permanece limitada a 2K.

## Verificacao
- Projeto recompilado em Unity 6000.7.0f1 sem erros C# encontrados no log da recompilacao.
- 22 texturas do acervo foram disponibilizadas na pasta Resources do projeto.
- O objeto Solar System Stage foi vinculado diretamente a SampleScene.unity.

## Revisao visual da etapa
- Vista inicial quase vertical, semelhante ao plano orbital da referencia.
- Orbitas desenhadas como linhas circulares 3D.
- Sol centralizado e destaque visual preservado.
- Botao direito gira a camera ao redor do alvo.
- Botao do meio arrasta o plano da camera.
- Scroll aproxima e afasta.
- Teclas W, A, S e D deslocam o centro observado.
- Clique em planetas centraliza a camera no corpo selecionado.
- Script validado por compilacao C# isolada com assemblies do Unity 6000.7.

## Controles KSP-like da camera
- Botao esquerdo: analisa o planeta clicado.
- Botao direito: orbita livremente a camera ao redor do ponto observado.
- Botao do meio: desloca o centro da camera em tela.
- Scroll: zoom continuo, com limites para nao perder o sistema.
- WASD ou setas: move o foco lateralmente.
- Shift: aumenta a velocidade de deslocamento.
- F: reenquadra o corpo selecionado.
- E: alterna entre rastrear o corpo ou liberar a camera.
- C: percorre os corpos e o Sol.
- Home ou Esc: remove o rastreio ou retorna a visualizacao geral.
- Qualquer orbita, pan, zoom ou movimento com teclado libera automaticamente o rastreio forcado.
- Planos orbitais ajustados para ficarem quase alinhados ao plano da Terra, com pequenas variacoes visuais de 0 a 1,9 graus; Lua continua orbitando a Terra.
- Corpos planetarios reduzidos em 10% para equilibrar a escala visual.
- A camera permanece presa ao planeta selecionado durante orbita, zoom e pan; o offset do pan acompanha o corpo enquanto ele se move.
- Orbitas redesenhadas com 1024 pontos, linhas mais espessas, cores mais claras e juncoes suaves.
- Anti-aliasing MSAA 4x habilitado no perfil PC/URP.
- Resolucao padrao Standalone configurada para 2560x1440.
- As 22 texturas em Assets/Textures/Planetas ja estao configuradas com maxTextureSize 2048 ou menor; os arquivos-fonte foram preservados.

## Materiais planetarios
- O script de Editor cria materiais persistentes URP/Lit em Assets/Resources/SolarSystem/Materials.
- Cada material usa a textura correspondente de Assets/Textures/Planetas, Base Map branco e tiling 1,1.
- O Sol usa 2k_sun.jpg tambem como Emission Map, com intensidade 1,5.
- O gerador do sistema solar atribui os materiais por nome do corpo ao Renderer criado.
- Materiais aplicados na cena: Mercurio/2k_mercury.jpg, Venus/2k_venus_atmosphere.jpg, Terra/2k_earth_daymap.jpg, Marte/2k_mars.jpg, Jupiter/2k_jupiter.jpg, Saturno/2k_saturn.jpg e Sol/2k_sun.jpg. Os materiais de Urano e Netuno continuam no projeto, sem objetos correspondentes na cena.

## Fundo do universo
- O fundo usa o shader Skybox/Panoramic com a textura equiretangular 8k_stars_milky_way.jpg.
- A textura-fonte e 8K; o limite de importacao continua em 2K conforme a configuracao de qualidade anterior.

## Aparencia do Sol inspirada em Kerbol
- A superficie continua usando 2k_sun.jpg, com emissao mais quente e luz amarelo-dourada.
- Uma camada procedural cria manchas solares escuras sobre a superficie; o Sol gira com periodo de 20 dias simulados.
- Uma corona dourada, aditiva e voltada para a camera, ajusta seu tamanho com a distancia para continuar visivel como o halo de Kerbol.
- Referencia visual e descritiva: [Kerbol - Kerbal Space Program Wiki](https://wiki.kerbalspaceprogram.com/wiki/Kerbol). A pagina descreve a estrela amarela, as manchas solares e a corona visivel.

## Revisao dos aneis de Saturno
- A geometria corrigida representa os aneis principais entre aproximadamente 1,24 e 2,30 raios de Saturno, evitando o grande espaco vazio entre o planeta e o inicio dos aneis.
- A malha usa 1024 segmentos angulares, material URP/Lit transparente frente e verso e nao projeta sombras.
- A inclinacao axial aplicada ao planeta e de 26,73 graus; como os aneis sao filhos de Saturno, acompanham essa inclinacao.
- Referencia consultada: [NASA - Saturn Facts](https://science.nasa.gov/saturn/facts/). A NASA descreve os aneis A, B e C, a Divisao de Cassini entre A e B e a extensao total do sistema, incluindo aneis externos tenueis, de ate 282.000 km.

## Perfis fisicos e ambientais dos corpos
- Criado `Assets/Scripts/PlanetaryProfileCatalog.cs` com perfis consultaveis para Sol, Mercurio, Venus, Terra, Lua, Marte, Jupiter e Saturno.
- Ao selecionar um corpo, o painel agora apresenta um resumo com rolagem: massa, raio medio, densidade media, gravidade de referencia, velocidade de escape, temperatura, pressao, atmosfera/exosfera, estrutura, caracteristicas, aneis, campo magnetico, rotacao, inclinacao axial e dados orbitais.
- As unidades estao identificadas no painel: massa em kg, raio em km, densidade em kg/m³, gravidade em m/s², velocidade de escape em km/s, temperatura em °C e pressao em kPa.
- As propriedades fisicas usam valores de referencia reais e ficam separadas do raio e das distancias comprimidos usados para desenhar o sistema. A inclinacao orbital real tambem e separada da inclinacao visual simplificada das orbitas.
- Jupiter e Saturno estao marcados como gigantes gasosos sem superficie solida definida; seus valores de temperatura e gravidade sao explicitamente de referencia, e o painel nao sugere que tenham uma superficie para pouso.
- O catalogo dispoe de `PlanetaryProfileCatalog.TryGetProfile(nome, out perfil)` e `GetRequiredProfile(nome)` para consulta por sistemas futuros. O catalogo apenas armazena e exibe dados; gravidade simulada, atmosfera volumetrica, terreno e voo nao estao implementados nesta etapa.
- O perfil do Sol usa dados solares reais; sua animacao visual continua com o periodo de 20 dias simulados, inspirado em Kerbol conforme a etapa anterior.

### Fontes dos dados
- Valores comparaveis de massa, diametro, densidade, gravidade, velocidade de escape, rotacao, dia solar, orbita, temperatura, pressao e campo magnetico: [NASA/NSSDC - Planetary Fact Sheet (Metric)](https://nssdc.gsfc.nasa.gov/planetary/factsheet/).
- Atmosferas, estruturas e caracteristicas: [Mercurio](https://science.nasa.gov/mercury/facts/), [Venus](https://science.nasa.gov/venus/venus-facts/), [Terra](https://science.nasa.gov/earth/facts/), [Lua](https://science.nasa.gov/moon/facts/), [Marte](https://science.nasa.gov/mars/facts/), [Jupiter](https://science.nasa.gov/jupiter/facts/), [Saturno](https://science.nasa.gov/saturn/facts/) e [Sol](https://science.nasa.gov/sun/facts/).
- Temperaturas, pressoes e algumas caracteristicas ambientais variam por altitude, latitude, estacao e metodo de referencia; os valores do painel sao aproximacoes documentadas, nao perfis atmosfericos completos.

## Mapa inicial do Centro Espacial na Terra
- O ZIP fornecido foi analisado como referencia de organizacao: possui modulos separados para hangar, mapa 3D e modelos, alem das texturas de grama. O codigo original nao foi reutilizado.
- A imagem de referencia mostra uma base vista de cima em angulo, com pista, plataforma de lancamento, hangar, predios administrativos, antena e arvores. A cena Unity agora gera uma composicao propria desse tipo ao iniciar.
- A base usa `Assets/Scripts/EarthSpaceCenter.cs` para construir terreno, pista demarcada, vias de servico, plataforma com torre estatica, predios, domo de pesquisa, antena, bandeira, arvores e morros.
- Os nomes e propositos das instalacoes aparecem sobre cada predio: Hangar de montagem, Controle de Missao, Pesquisa, Rastreamento, Astronautas, Oficina tecnica, Pista e Plataforma de lancamento. Nesta etapa sao elementos visuais, ainda sem funcoes interativas.
- A textura de grama `terra_grama.png` foi retirada do ZIP para `Assets/Resources/SolarSystem/Textures/terra_grama.png` e aplicada ao terreno; os modelos e demais elementos da base sao criados proceduralmente no Unity.
- A camera inicia na base terrestre. **M** alterna entre o Centro Espacial e a vista do Sistema Solar; **Home** reenquadra a vista atual. O controle de camera por mouse e teclado continua disponivel.
- O foguete, a simulacao de voo, a gravidade dinamica e as funcoes de cada predio nao fazem parte desta etapa; o mapa e apenas a primeira cena visual da Terra.

