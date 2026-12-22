# Digoo — by @Havylliard

<p align="center">
  <img src="assets/digoo-logo-8b.png" width="180" alt="Logo Digoo 8b">
</p>

Leitor leve de temperatura para o display digital de water coolers que usam o
aplicativo **DIGOO Display** e plataformas white-label equivalentes.

Desenvolvido por **@Havylliard**, da **[8bits.tec.br](https://8bits.tec.br)**.

## Water cooler Digoo não mostra a temperatura?

O **digoo-leve** (DigooLeve) é um software gratuito e de código aberto para o display
digital de temperatura (display numérico) de water cooler **DIGOO** com USB
`VID_5131&PID_2007`. Ele substitui o app **DIGOO Display** e mostra a
temperatura da CPU no visor da bomba, no Windows x64.

Use se você procura por:

- software / programa / driver para water cooler Digoo
- Digoo Hydrocool 240mm: temperatura não aparece no display
- display do water cooler apagado ou sem marcar temperatura
- DIGOO Display pesado ou consumindo muita memória RAM
- water cooler digital temperature display software / driver

**English:** lightweight open-source replacement for the DIGOO Display app.
Shows CPU temperature on Digoo AIO water cooler digital displays
(USB HID 5131:2007) on Windows.

## 🔥 Por que este projeto existe

O aplicativo original é um programa Electron de aproximadamente 325 MB, feito
para atender várias marcas e modelos de uma mesma plataforma. Para quem só
quer ver a temperatura do processador em um display de dois dígitos, ele é
pesado demais.

Em um caso real, o aplicativo original chegou a usar **3.056 MB de RAM em
3 processos**, com comportamento de vazamento de memória, apenas para mostrar
a temperatura da CPU no water cooler.

Este leitor faz somente o necessário:

- lê a temperatura da CPU com o LibreHardwareMonitor;
- suaviza a leitura para o número não oscilar a cada segundo;
- envia o valor ao display USB a cada 200 ms;
- inicia automaticamente no logon do Windows;
- usa aproximadamente **3,3 MB de RAM** no PC em que foi testado.

É a mesma função, sem a plataforma inteira rodando junto.


> [!CAUTION]
> **Isso é defeito conhecido.** Segundo relatos de usuários, a própria marca que
> vende esses displays reconhece o problema de consumo no Reclame Aqui, mas nunca
> cobra conserto do vendedor white-label que fornece o aplicativo. Enquanto a
> correção oficial não vem, este leitor resolve pelo lado do usuário.

## 📸 Fotos reais do teste

<p align="center">
  <img src="imgs/display-funcionando.jpg?v=2" width="300" alt="Display do water cooler funcionando com o leitor leve">
  <img src="imgs/app-original-monitor.png" width="420" alt="Monitor de hardware do aplicativo original">
</p>
<p align="center"><em>Esquerda: display funcionando com o leitor leve. Direita: monitor do aplicativo original.</em></p>

<p align="center">
  <img src="imgs/placa-display.jpg?v=2" width="260" alt="Placa do display do water cooler">
  <img src="imgs/placa-bomba-leds.jpg?v=2" width="260" alt="Placa da bomba e dos LEDs do water cooler">
</p>
<p align="center"><em>Placas abertas durante a investigação: display e bomba/LEDs compartilham a mesma placa.</em></p>

## 🛠️ Como instalar

Requisitos: Windows x64, display USB HID `VID_5131&PID_2007` e permissão de
administrador.

> [!WARNING]
> **Antes de abrir o leitor, desinstale o DIGOO Display original ou tire ele da
> inicialização do Windows.** Se os dois rodarem juntos, brigam pelo mesmo
> display: o número oscila, pisca e pode apagar. O instalador pergunta e faz
> isso por você, com backup do que foi removido.

1. Baixe este repositório (botão verde **Code** → **Download ZIP**) e extraia a pasta.
2. Abra a pasta `instalador`, clique com o botão direito em **`instalar.bat`**
   e escolha **Executar como administrador**.
3. O instalador confere o display, instala o LibreHardwareMonitor (leitura do
   sensor), compila o leitor em `C:\DigooLeve`, cria a tarefa de inicialização
   no logon e já liga o display.
4. No meio do caminho ele pergunta se pode tirar o aplicativo original da
   inicialização do Windows. Se aceitar, o que foi removido fica registrado em
   `C:\DigooLeve\backup-inicializacao.txt`. **Não rode os dois ao mesmo tempo**:
   os dois mandam valor pro mesmo display e o número oscila.
5. Reinicie o PC pra conferir: após o login, o display volta sozinho com a
   temperatura da CPU.

Para remover, execute `instalador\desinstalar.ps1` como administrador: ele para
o leitor, apaga a tarefa agendada e a pasta `C:\DigooLeve`.

O log fica em `C:\DigooLeve\DigooLeve.log` e registra a temperatura exibida.

## ✅ Compatibilidade confirmada

- Windows x64;
- display USB HID `VID_5131&PID_2007`;
- usage page HID `0xFF00`;
- display numérico de temperatura do water cooler.

Outros modelos da mesma plataforma usam códigos USB e formatos de pacote
diferentes. Eles ainda precisam ser testados antes de serem anunciados como
compatíveis. Se o seu modelo for diferente, abra uma issue informando o código
USB do display.

## 🔎 O que encontramos investigando o aplicativo original

Nada aqui é chute: tudo abaixo foi lido no código do próprio aplicativo
instalado (`resources\app.asar`), durante a investigação que deu origem a
este projeto.

- O aplicativo é uma **plataforma white-label chinesa**: o mesmo programa
  atende várias marcas com a logo trocada. No código aparecem **DIGOO,
  DIGOO_new, DIGOO_Display, darkFlash, COUGAR_Digital** e referências a
  **MSI e Thermaltake (TT)** nos comentários da lista de displays, além de
  uma classe própria para dispositivos **Aigo** e da origem
  **LOVINGCOOL_Display** na configuração da DIGOO.
- A lista de displays HID compatíveis (`hidWhiteList`) traz o controlador
  `VID 20785` (0x5131) com **PIDs de 8199 a 8208**. O modelo testado neste
  projeto é o **PID 8199** (`VID_5131&PID_2007`).
- Existe uma lista separada para a COUGAR (`COUGAR_Digital_HID_WHITE_LIST`),
  com **PIDs de 8209 a 8213** e os modelos comentados no código: **LQX Liquid
  Cooler** e **FRZ 813, FRZ 612, FRZ 412 e FRZ 410 Air Cooler**.
- O envio ao display tem **quatro formatos de pacote** no código: o
  **padrão** (o do modelo testado aqui), `isNewHID` (quando a usage page é
  12), `isFirstPlayer` (PIDs 8207 e um controlador 4791/4097) e `isYCC`
  (controlador 6700/17229 com usage page 65281).
- No formato padrão, o pacote começa com
  `[1, 0, 1, 2, temperatura inteira, decimais, ...]` e carrega também
  utilização, potência, clock, fan, data/hora e modo de exibição — mesmo
  quando o display só mostra dois dígitos. O envio é repetido a cada
  **200 ms**; se parar de enviar, o display apaga.
- A configuração da DIGOO no código é `hidOnly: true`, só para o display
  `20785/8199`: o aplicativo **não comanda o neon/anel de LED** desse modelo.
  O controle de luz que existe no código (`LightClass`) é para outro
  dispositivo, serial USB `1A86:8040`, de outra família de produtos.
- O aplicativo original é **Electron** (app.asar de aproximadamente 325 MB),
  usa **koffi** para chamar DLLs do Windows, **sharp** para imagem e lê
  sensores com `SystemInfos.exe` + `HWiNFO32/64.dll` na pasta
  `resources\main\SDK`. A interface tem tradução `zhCN`, confirmando a
  origem chinesa da plataforma.
- Testando o display do modelo 8199: valores acima de 99 são **limitados a
  99** pelo firmware, e mudar os campos de modo de exibição ou os bytes de
  cabeçalho não muda o desenho. Ou seja, esse painel **só sabe desenhar
  número de temperatura** — não existe modo letra.

É por isso que este projeto existe: a plataforma foi feita para atender todo
mundo ao mesmo tempo, e quem só quer a temperatura no display paga o preço
em memória. Aqui, cada modelo entra só depois de testado de verdade.

## 🌈 RGB/neon da placa e ventoinhas sincronizadas

O display de temperatura é uma coisa; o **RGB/neon da placa** e as
**ventoinhas** são outra — e esse leitor não comanda nenhum dos dois. Para
essa parte funcionar, é fiação:

- **RGB/neon apagado:** precisa de um **cabo adaptador Molex 12V** alimentando
  a bomba direto da fonte. Quando a bomba divide o terra com o sinal de 5V do
  neon, a corrente da bomba atrapalha esse sinal e o neon não acende junto com
  o display. Com a bomba recebendo 12V constantes direto da fonte, o caminho
  do neon fica livre. Confira se o adaptador é mesmo o modelo **12V** (não um
  redutor de 5V/7V) e faça a troca com o **PC desligado**.
- **Ventoinhas acompanhando o resto do PC:** precisa de uma **controladora
  de 3 pinos**. É ela que faz as ventoinhas do water cooler ficarem
  correspondentes com as outras ventoinhas do computador, em vez de cada uma
  girar/acender por conta própria.
- **Sua controladora é de 6 pinos?** Então precisa também do **cabo
  adaptador** para ligar nela. Sem o adaptador, o conector não encaixa do
  jeito certo — não force.

<p align="center"><img src="imgs/cabo-molex-12v.jpg" width="420" alt="Foto 1 — cabo Molex 12V"></p>

**Foto 1 — cabo Molex 12V:** alimenta a bomba direto da fonte, com 12V
constantes, para resolver o RGB/neon da placa.

<p align="center"><img src="imgs/cabo-adaptador-controladora-6-pinos.jpg" width="420" alt="Foto 2 — cabo de 5V 3 pinos para 6 pinos"></p>

**Foto 2 — cabo de 5V 3 pinos para 6 pinos:** transfere ventiladores ARGB,
coletes de memória, barras de luz, placas de luz e outros equipamentos com
interface de 5V 3 pinos para o 6 pinos do ventilador/controladora.

## ⚠️ Importante

Não execute este leitor ao mesmo tempo que o aplicativo original. Os dois
enviam valores para o mesmo display e o número passa a oscilar.

Este projeto não redistribui código, arquivos ou recursos do aplicativo
original. É uma implementação própria que conversa com o hardware.

## 🙏 Créditos

- Desenvolvimento: **@Havylliard**
- Empresa: **[8bits.tec.br](https://8bits.tec.br)**
- Leitura de sensores: [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor)

## 📄 Licença

Este projeto é software livre, distribuído sob a [licença MIT](LICENSE).
Você pode usar, copiar, modificar e redistribuir, mantendo o aviso de
copyright e a licença.

## 🔍 Termos relacionados

Water cooler Digoo Hydrocool 240mm, display de temperatura, tela de
temperatura, visor numérico, aplicativo / software / programa leve substituto,
download de driver, USB HID, VID_5131, PID_2007, 5131:2007, DIGOO Display
pesado, consumo de memória RAM alto, display apagado, temperatura não aparece,
AIO cooler digital display, CPU temperature display Windows, programa leve
para water cooler, alternativas ao app oficial (Round5 Boreah, Rise Mode,
Husky e outros white-label usam plataformas parecidas, mas este leitor é
provado no display DIGOO VID_5131&PID_2007).
