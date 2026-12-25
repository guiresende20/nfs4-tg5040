/* render_test: o driver THRASH real (upstream/src/platform/sdl_video.c) com cenas sintéticas, sem arquivos do jogo.
   Compilado duas vezes (OpenGL 3.3 e, com -DNFS4_GLES, OpenGL ES 3.0); tools/render_compare.py compara os PNGs.
   No portátil, o mesmo programa serve de prova do driver gráfico.
   Uso: render_test <pasta de saída> [quadros do teste de velocidade]
   As opções do driver vêm do ambiente: SDL3THRASH_RENDER, _MSAA, _FXAA, _ANISOTROPY, _SMOOTH_IMAGES... */
#include <stdlib.h>
#include <SDL3/SDL.h>
#include "sdl_video.h"

static SDL_Window *win;
static const char *outdir;
static int failures;

/* o que o driver pede da plataforma */
void sdlp_log(const char *fmt, ...)
{
    va_list ap;
    char b[1024];
    va_start(ap, fmt);
    SDL_vsnprintf(b, sizeof(b), fmt, ap);
    va_end(ap);
    SDL_Log("%s", b);
    if (SDL_strstr(b, "ERROR") != NULL)
        failures++;
}
const char *sdlp_cfg_str(const char *key, char *buf, int n) { (void)key; (void)buf; (void)n; return NULL; }
void *sdlp_sdl_window(void) { return win; }

/* o quadro apresentado (FXAA + gama), lido antes da troca: -DSDL_GL_SwapWindow=test_swap em sdl_video.c */
static const char *swap_name;
bool test_swap(SDL_Window *w)
{
    if (swap_name != NULL) {
        typedef void (SDLCALL *readpx_fn)(int, int, int, int, unsigned, unsigned, void *);
        readpx_fn rp = (readpx_fn)SDL_GL_GetProcAddress("glReadPixels");
        int cw, ch;
        char p[600];
        SDL_Surface *s;
        SDL_GetWindowSizeInPixels(w, &cw, &ch);
        s = SDL_CreateSurface(cw, ch, SDL_PIXELFORMAT_ABGR8888);
        rp(0, 0, cw, ch, 0x1908, 0x1401, s->pixels);
        SDL_FlipSurface(s, SDL_FLIP_VERTICAL);
        SDL_snprintf(p, sizeof(p), "%s/%s.png", outdir, swap_name);
        if (!SDL_SavePNG(s, p)) { SDL_Log("ERROR %s: %s", p, SDL_GetError()); failures++; }
        SDL_DestroySurface(s);
        swap_name = NULL;
    }
#undef SDL_GL_SwapWindow
    return SDL_GL_SwapWindow(w);
}

typedef struct V { float x, y, z, rhw; unsigned col, spec; float u, v; } V;
typedef struct Lock { unsigned p32; int pitch, fmt, w, h; void *pixels; } Lock;

#ifdef _WIN32
#define SC __stdcall
#else
#define SC
#endif
static int (SC *t_init)(void);
static int (SC *t_mode)(int, int, int);
static int (SC *t_state)(unsigned, intptr_t);
static int (SC *t_talloc)(int, int, int, int, int);
static int (SC *t_tupdate)(int, void *, unsigned *);
static int (SC *t_clear)(void);
static int (SC *t_clip)(int, int, int, int);
static int (SC *t_flip)(void);
static int (SC *t_window)(int);
static void (SC *t_quad)(V *, V *, V *, V *);
static void (SC *t_line)(V *, V *);
static void (SC *t_point)(V *);
static void *(SC *t_lock)(void);
static int (SC *t_unlock)(void *);
static int (SC *t_read)(int, int, int, int, void *);
static int (SC *t_write)(int, int, int, int, void *);
static int (SC *t_sync)(int);

static void *proc(const char *n)
{
    void *p = sdlv_thrash_proc(n);
    if (p == NULL) { SDL_Log("ERROR: sem export %s", n); SDL_Quit(); exit(2); }
    return p;
}

static intptr_t fbits(float f) { int i; SDL_memcpy(&i, &f, 4); return i; }

static void quadz(float x0, float y0, float x1, float y1, float z, float w0, float w1, unsigned c, float um, float vm)
{
    V a = { x0, y0, z, 1 / w0, c, 0, 0, 0 }, b = { x1, y0, z, 1 / w0, c, 0, um, 0 };
    V d = { x1, y1, z, 1 / w1, c, 0, um, vm }, e = { x0, y1, z, 1 / w1, c, 0, 0, vm };
    t_quad(&a, &b, &d, &e);
}
static void rect(float x0, float y0, float x1, float y1, unsigned c) { quadz(x0, y0, x1, y1, 0.5f, 1, 1, c, 1, 1); }

static void reset(unsigned bg)
{
    t_window(2);
    t_clip(0, 0, 640, 480);
    t_state(1, 0); t_state(2, 0); t_state(3, bg); t_state(4, 0); t_state(6, 1); t_state(7, 1); t_state(10, 2);
    t_state(0xd, 0); t_state(0x24, 0); t_state(0x28, 3); t_state(0x68, 0); t_state(0x6a, 1); t_state(0x15, 0);
    t_state(0x2e, fbits(1.0f));
    t_clear();
}

static void shot(const char *name)
{
    char p[600];
    SDL_snprintf(p, sizeof(p), "%s/%s.png", outdir, name);
    if (!sdlv_save_frame(p)) { SDL_Log("ERROR: %s", p); failures++; }
}

/* um padrão assimétrico, com R, G, B e A diferentes: troca de canais ou de eixo aparece */
static unsigned pat(int x, int y, int n)
{
    unsigned r = x * 255 / (n - 1), g = y * 255 / (n - 1), b = ((x / 4 + y / 4) & 1) ? 255 : 40;
    unsigned a = (x - n / 2) * (x - n / 2) + (y - n / 2) * (y - n / 2) < n * n / 5 ? 255 : 0;
    return a << 24 | r << 16 | g << 8 | b;
}
static int mktex(int n, int fmt)
{
    static unsigned px32[256 * 256];
    static unsigned short px16[256 * 256];
    int x, y, h = t_talloc(n, n, fmt, 0, 0);
    for (y = 0; y < n; y++)
        for (x = 0; x < n; x++) {
            unsigned c = pat(x, y, n), a = c >> 24, r = (c >> 16) & 255, g = (c >> 8) & 255, b = c & 255;
            px32[y * n + x] = c;
            px16[y * n + x] = (unsigned short)(fmt == 3 ? (a >> 7) << 15 | (r >> 3) << 10 | (g >> 3) << 5 | b >> 3
                              : fmt == 4 ? (r >> 3) << 11 | (g >> 2) << 5 | b >> 3
                              : ((x * 15 / (n - 1)) << 12 | (r >> 4) << 8 | (g >> 4) << 4 | b >> 4));
        }
    if (h == 0 || !t_tupdate(h, fmt == 6 ? (void *)px32 : (void *)px16, NULL)) { SDL_Log("ERROR: textura %d", fmt); failures++; }
    return h;
}

/* RENDER_TEST_DEVICE=1: som (um tom de meio segundo) e controles (12 s registrando eixos e botões) */
static void device_probe(void)
{
    SDL_AudioSpec sp = { SDL_AUDIO_S16, 2, 44100 };
    SDL_AudioStream *au;
    SDL_JoystickID *ids;
    Uint64 end;
    int i, n = 0;

    if (!SDL_InitSubSystem(SDL_INIT_AUDIO) || (au = SDL_OpenAudioDeviceStream(SDL_AUDIO_DEVICE_DEFAULT_PLAYBACK, &sp, NULL, NULL)) == NULL) {
        SDL_Log("ERROR som: %s", SDL_GetError());
        failures++;
    } else {
        static Sint16 pcm[44100];
        for (i = 0; i < 22050; i++)
            pcm[i * 2] = pcm[i * 2 + 1] = (Sint16)(6000 * SDL_sinf(i * 440 * 6.2831853f / 44100));
        SDL_PutAudioStreamData(au, pcm, sizeof(pcm));
        SDL_ResumeAudioStreamDevice(au);
        SDL_Delay(700);
        SDL_Log("som: driver %s, resta na fila %d bytes (esperado 0)", SDL_GetCurrentAudioDriver(), SDL_GetAudioStreamQueued(au));
        SDL_DestroyAudioStream(au);
    }
    if (!SDL_InitSubSystem(SDL_INIT_GAMEPAD)) { SDL_Log("ERROR controle: %s", SDL_GetError()); failures++; return; }
    ids = SDL_GetJoysticks(&n);
    SDL_Log("controles: %d", n);
    for (i = 0; i < n; i++) {
        char *m = NULL;
        if (SDL_IsGamepad(ids[i])) { SDL_Gamepad *g = SDL_OpenGamepad(ids[i]); m = SDL_GetGamepadMapping(g); }
        else SDL_OpenJoystick(ids[i]);
        SDL_Log("  %s, %04x:%04x, mapa: %s", SDL_GetJoystickNameForID(ids[i]), SDL_GetJoystickVendorForID(ids[i]),
                SDL_GetJoystickProductForID(ids[i]), m ? m : "(sem mapa)");
        SDL_free(m);
    }
    SDL_free(ids);
    SDL_Log("aperte cada botao, um de cada vez, e mova os analogicos (12 s)");
    end = SDL_GetTicks() + 12000;
    while (SDL_GetTicks() < end) {
        SDL_Event e;
        while (SDL_PollEvent(&e)) {
            if (e.type == SDL_EVENT_GAMEPAD_BUTTON_DOWN)
                SDL_Log("  botao %s", SDL_GetGamepadStringForButton((SDL_GamepadButton)e.gbutton.button));
            else if (e.type == SDL_EVENT_JOYSTICK_BUTTON_DOWN)
                SDL_Log("  botao bruto %d", e.jbutton.button);
            else if (e.type == SDL_EVENT_GAMEPAD_AXIS_MOTION && SDL_abs(e.gaxis.value) > 28000)
                SDL_Log("  eixo %s %d", SDL_GetGamepadStringForAxis((SDL_GamepadAxis)e.gaxis.axis), e.gaxis.value);
            else if (e.type == SDL_EVENT_KEY_DOWN)
                SDL_Log("  tecla %s", SDL_GetScancodeName(e.key.scancode));
        }
        SDL_Delay(5);
    }
}

int main(int argc, char **argv)
{
    static const int fmts[4] = { 3, 4, 6, 7 };
    static unsigned short rb[640 * 480];
    int tex[4], i, k, x, y, bench = argc > 2 ? SDL_atoi(argv[2]) : 0;
    SDL_WindowFlags fl = SDL_WINDOW_OPENGL;
    int w = 640, h = 480;

    outdir = argc > 1 ? argv[1] : "out";
    SDL_CreateDirectory(outdir);
    if (!SDL_Init(SDL_INIT_VIDEO)) { SDL_Log("ERROR SDL_Init: %s", SDL_GetError()); return 2; }
    SDL_Log("SDL %d, driver de video %s", SDL_GetVersion(), SDL_GetCurrentVideoDriver());
    if (SDL_getenv("RENDER_TEST_FULLSCREEN") != NULL) {
        const SDL_DisplayMode *m = SDL_GetDesktopDisplayMode(SDL_GetPrimaryDisplay());
        if (m != NULL) { w = m->w; h = m->h; }
        fl |= SDL_WINDOW_FULLSCREEN;
    }
#ifdef NFS4_GLES
    sdlv_gl_attributes();
#endif
    win = SDL_CreateWindow("render_test", w, h, fl);
    if (win == NULL) { SDL_Log("ERROR janela: %s", SDL_GetError()); return 2; }
#define P(v, n) *(void **)&v = proc("_THRASH_" n)
    P(t_init, "init@0"); P(t_mode, "setvideomode@12"); P(t_state, "setstate@8"); P(t_talloc, "talloc@20");
    P(t_tupdate, "tupdate@12"); P(t_clear, "clearwindow@0"); P(t_clip, "clip@16"); P(t_flip, "pageflip@0");
    P(t_window, "window@4"); P(t_quad, "drawquad@16"); P(t_line, "drawline@8"); P(t_point, "drawpoint@4");
    P(t_lock, "lockwindow@0"); P(t_unlock, "unlockwindow@4"); P(t_read, "readrect@20"); P(t_write, "writerect@20");
    P(t_sync, "sync@4");
    if (!t_init() || !t_mode(1, 2, 1)) { SDL_Log("ERROR: o driver nao iniciou"); return 2; }
    for (i = 0; i < 4; i++)
        tex[i] = mktex(64, fmts[i]);

    /* 1: cores dos vértices e limpeza */
    reset(0xff204060);
    { V a = { 40, 40, .5f, 1, 0xffff0000, 0, 0, 0 }, b = { 600, 40, .5f, 1, 0xff00ff00, 0, 0, 0 },
        c = { 600, 440, .5f, 1, 0xff0000ff, 0, 0, 0 }, d = { 40, 440, .5f, 1, 0x80ffffff, 0, 0, 0 };
      t_quad(&a, &b, &c, &d); }
    shot("01_cores");
    /* 2: os quatro formatos de textura; em cima com filtro, embaixo reduzidas (mipmaps) */
    reset(0xff808080);
    for (i = 0; i < 4; i++) {
        t_state(1, tex[i]);
        rect(10 + i * 158.f, 20, 160 + i * 158.f, 170, 0xffffffff);
        rect(10 + i * 158.f, 200, 42 + i * 158.f, 232, 0xffffffff);
        rect(60 + i * 158.f, 200, 74 + i * 158.f, 214, 0xffffffff);
        t_state(0x24, 0x80);
        rect(10 + i * 158.f, 260, 160 + i * 158.f, 410, 0xffc0ffc0);
        t_state(0x24, 0);
    }
    shot("02_formatos");
    /* 3: as quatro misturas */
    reset(0xff306090);
    for (i = 0; i < 4; i++) {
        t_state(0x68, i);
        t_state(1, 0);
        rect(10 + i * 158.f, 20, 160 + i * 158.f, 170, 0x80ff8040);
        t_state(1, tex[3]);
        rect(10 + i * 158.f, 200, 160 + i * 158.f, 350, 0xc0ffffff);
    }
    shot("03_misturas");
    /* 4: bordas: prender, repetir, espelhar; perspectiva */
    reset(0xff000000);
    for (i = 0; i < 3; i++) {
        t_state(0xd, i);
        t_state(1, tex[1]);
        quadz(10 + i * 210.f, 10, 200 + i * 210.f, 200, .5f, 1, 1, 0xffffffff, 3, 3);
        quadz(10 + i * 210.f, 230, 200 + i * 210.f, 460, .5f, 40, 2, 0xffffffff, 4, 8);
    }
    shot("04_bordas_perspectiva");
    /* 5: profundidade, com as funções de comparação e sem escrita */
    reset(0xff101010);
    t_state(4, 1); t_state(0x6a, 1);
    t_clear();
    rect(100, 100, 400, 350, 0xffff0000);
    quadz(200, 150, 500, 400, .7f, 1, 1, 0xff00ff00, 1, 1);
    quadz(250, 50, 350, 450, .3f, 1, 1, 0xff0000ff, 1, 1);
    t_state(0x28, 7); t_state(0x6a, 0);
    quadz(20, 300, 300, 330, .9f, 1, 1, 0xffffff00, 1, 1);
    t_state(0x28, 1);
    quadz(20, 200, 600, 220, .4f, 1, 1, 0xffff00ff, 1, 1);
    shot("05_profundidade");
    /* 6: neblina: linear, exp, exp2 */
    reset(0xff000000);
    t_state(0xf, 0xffa0b0c0);
    for (i = 0; i < 3; i++) {
        static const int cv[3] = { 2, 4, 8 };
        t_state(0xe, fbits(0.002f));
        t_state(0x15, cv[i]); t_state(0x15, 1);
        t_state(1, tex[2]);
        quadz(10 + i * 210.f, 10, 200 + i * 210.f, 460, .5f, i ? 1500.f : 60000.f, 10, 0xffffffff, 2, 2);
    }
    shot("06_neblina");
    /* 7: linhas e pontos */
    reset(0xff000000);
    for (i = 0; i < 12; i++) {
        V a = { 320, 240, .5f, 1, 0xffffffff, 0, 0, 0 }, b = { 320 + 280 * SDL_cosf(i * .5236f), 240 + 200 * SDL_sinf(i * .5236f), .5f, 1, 0xffff8000, 0, 0, 0 };
        V p = { 20.f + i * 9, 20, .5f, 1, 0xff00ffff, 0, 0, 0 };
        t_line(&a, &b); t_point(&p);
    }
    shot("07_linhas_pontos");
    /* 8: leitura e escrita dos pixels: ida e volta em 565, trava da janela */
    reset(0xff000000);
    for (y = 0; y < 64; y++)
        for (x = 0; x < 256; x++)
            rb[y * 256 + x] = (unsigned short)(((x >> 3) << 11) | (y << 5) | ((x ^ y) & 31));
    t_write(30, 30, 256, 64, rb);
    {
        static unsigned short back[256 * 64];
        int bad = 0;
        t_read(30, 30, 256, 64, back);
        for (i = 0; i < 256 * 64; i++)
            bad += back[i] != rb[i];
        if (bad) { SDL_Log("ERROR: 565 ida e volta: %d pixels diferentes", bad); failures++; }
        else SDL_Log("565 ida e volta: exato");
    }
    {
        Lock *l = t_lock();
        for (y = 0; l != NULL && y < 100; y++)
            for (x = 0; x < 200; x++)
                ((unsigned short *)l->pixels)[(300 + y) * (l->pitch / 2) + 400 + x] = (unsigned short)(x > y ? 0xf800 : 0x07ff);
        if (l == NULL || l->fmt != 4) { SDL_Log("ERROR: lockwindow"); failures++; }
        t_unlock(l);
    }
    shot("08_pixels");
    /* 9: imagem em ladrilhos, sem filtro (telas de carregamento) */
    reset(0xff000000);
    t_state(7, 0);
    for (i = 0; i < 6; i++)
        for (k = 0; k < 4; k++) {
            t_state(1, tex[1]);
            rect(100 + i * 64.f, 100 + k * 64.f, 164 + i * 64.f, 164 + k * 64.f, 0xffffffff);
        }
    t_state(7, 1); t_state(1, 0);
    rect(10, 10, 40, 40, 0xffffffff);
    shot("09_ladrilhos");
    /* 10: recorte e o quadro apresentado, com gama */
    reset(0xff000000);
    t_clip(100, 80, 540, 400);
    t_state(3, 0xff4080c0); t_clear();
    t_clip(0, 0, 640, 480);
    t_state(1, tex[0]);
    rect(200, 120, 440, 360, 0xffffffff);
    t_state(0x2e, fbits(1.4f));
    swap_name = "10_apresentado";
    t_flip();

    /* velocidade: um quadro parecido com o do jogo em trocas de estado (400 lotes) e em triângulos (12 mil) */
    if (bench > 0) {
        Uint64 t0;
        reset(0xff000000);
        t_sync(0);
        t0 = SDL_GetTicksNS();
        for (k = 0; k < bench; k++) {
            t_window(2);
            t_state(4, 1); t_state(0x6a, 1); t_state(0x28, 3);
            t_clear();
            for (i = 0; i < 400; i++) {
                t_state(1, tex[i & 3]);
                for (x = 0; x < 15; x++)
                    quadz((i % 20) * 32.f, (i / 20) * 24.f + x, (i % 20) * 32 + 60.f, (i / 20) * 24 + 40.f + x, .9f - i * .002f, 1, 1, 0xffffffff, 1, 1);
            }
            t_flip();
            { SDL_Event e; while (SDL_PollEvent(&e)) { } }
        }
        t_sync(0);
        SDL_Log("velocidade: %.1f quadros/s (%d quadros)", bench * 1e9 / (double)(SDL_GetTicksNS() - t0), bench);
    }
    if (SDL_getenv("RENDER_TEST_DEVICE") != NULL)
        device_probe();
    SDL_Log("render_test: %d falhas", failures);
    SDL_Quit();
    return failures != 0;
}
