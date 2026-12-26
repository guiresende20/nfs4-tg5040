# NFS4 High Stakes no TrimUI Smart Pro

*[English](README.md)*

![Capa](port/nfs4hs/cover.png)

Port não oficial do jogo de **Windows** Need for Speed: High Stakes (Road Challenge na Europa) para o TrimUI Smart Pro
(TG5040) com SpruceOS e PortMaster. Ele compila para o aparelho o [ehasis/nfs4](https://github.com/ehasis/nfs4), o jogo
recompilado em C. Roda em 1280x720, em tela larga, perto de 60 quadros por segundo, com vibração e acelerador analógico.

**Beta.** O port foi testado em um Smart Pro com SpruceOS 4.7.0. O instalador só foi testado no PC, com cartões simulados, e
ainda não em cartões de outras pessoas.

## O que você precisa

- Um TrimUI Smart Pro (TG5040) e o cartão dele com o SpruceOS (testado: 4.7.0). O PortMaster vem com o Spruce.
- **A sua cópia do jogo de PC**: o CD-ROM ou o `.iso` dele. Nenhum arquivo do jogo está aqui.
- Windows 10 ou 11, uns 600 MB livres no cartão e internet.

| Cópia do jogo | Funciona? |
| --- | --- |
| PC, relançamento Sold Out | Sim, testada |
| Outras edições de PC (High Stakes ou Road Challenge) | Provavelmente; o instalador avisa e você decide |
| **PlayStation (PSX)** | **Não.** Mesmo nome, outro programa |
| `.bin/.cue`, `.mdf`, `.nrg` | Converta para `.iso` antes |

## Instalar

1. Desligue o aparelho e ponha o cartão dele no PC.
2. Baixe o instalador (`Instalar.NFS4.no.TrimUI.exe`) em [Releases](../../releases) e abra-o. Ele fala português ou inglês, conforme o Windows.
3. Escolha o cartão e depois a ISO, o CD ou uma pasta. O instalador confere tudo antes de copiar.
4. Ejete o cartão. No aparelho, abra **PORTS** e depois **NFS4 High Stakes**.

O instalador nunca formata o cartão. Antes de qualquer mudança, ele guarda uma cópia dos seus saves no PC. Rode-o de novo para
atualizar, reparar ou remover o jogo; se a cópia for interrompida, ele continua de onde parou.

**O Windows vai mostrar um aviso**, porque o programa não tem assinatura digital paga. Compare o SHA-256 dele com o da página de
download e escolha *Mais informações > Executar assim mesmo*. Você também pode compilá-lo, como explicado abaixo.

Os menus do [Modern Patch](https://veg.by/en/projects/nfs4/), de VEG, são baixados do site do autor.

Controles, opções gráficas e instalação à mão: [port/nfs4hs/LEIAME.md](port/nfs4hs/LEIAME.md).

## Relatar um problema

Abra uma issue com a edição do seu jogo, a versão do Spruce e, se o jogo chegou a abrir, `Roms/ports/nfs4hs/log.txt` e
`Roms/ports/nfs4hs/gamedata/nfs4_sdl.log`. Não anexe arquivos do jogo.

## Compilar

No Windows com WSL2 (Ubuntu 26.04) e Git Bash. Os comandos estão em `AGENTS.md`, o que foi testado e onde em `STATUS.md`, e o
protocolo de fidelidade em `TESTES.md`.

```bash
bash tools/setup.sh                  # toolchains e o código do jogo, com o nosso patch
# no WSL, como root: tools/device/env.sh, sdl3.sh, build.sh e pack.sh -> build/port/nfs4hs.zip
bash tools/installer/build.sh        # o instalador, com o compilador C# que vem no Windows
```

## Licença

Nosso trabalho original está sob a [licença MIT](LICENSE). Ela não cobre o código recompilado do jogo, cujos direitos continuam
com seus donos: leia o [NOTICE](NOTICE). Sem ligação com a Electronic Arts.
