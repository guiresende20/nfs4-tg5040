/* tg5040_video.c: backend de vídeo do SDL 3.4.20 para o framebuffer do TrimUI Smart Pro (PowerVR GE8300, EGL sem sistema
 * de janelas: NativeWindowType 0). Entra no SDL pelo ponto de extensão SDL_VIDEO_DRIVER_PRIVATE; o SDL não é alterado.
 * Derivado do handkit (MIT, LICENSE.handkit), src/platform/sdl_handkit_video.c, commit
 * 75d0e6825005f86356afb581b178b69d17173098. Mudanças: SDL 3.4.20, sem Vulkan e sem Mali, teclado e mouse por evdev (o
 * teclado virtual do gptokeyb e teclados USB). O framebuffer só é aberto para ler o tamanho da tela.
 */
#include "SDL_internal.h"
#include "video/SDL_sysvideo.h"
#include "video/SDL_egl_c.h"
#include "events/SDL_events_c.h"
#ifdef SDL_INPUT_LINUXEV
#include "core/linux/SDL_evdev.h"
#endif
#include <linux/fb.h>
#include <sys/ioctl.h>
#include <fcntl.h>
#include <unistd.h>

struct SDL_WindowData {
    EGLSurface egl_surface;
};

static bool TgVideoInit(SDL_VideoDevice *device) {
    struct fb_var_screeninfo info;
    int fd = open("/dev/fb0", O_RDONLY);
    if (fd < 0) {
        return SDL_SetError("tg5040: cannot open /dev/fb0");
    }
    int result = ioctl(fd, FBIOGET_VSCREENINFO, &info);
    close(fd);
    if (result < 0) {
        return SDL_SetError("tg5040: cannot query framebuffer dimensions");
    }
    SDL_DisplayMode mode;
    SDL_zero(mode);
    mode.format = SDL_PIXELFORMAT_XRGB8888;
    mode.w = info.xres;
    mode.h = info.yres;
    mode.refresh_rate = 60;
    if (SDL_AddBasicVideoDisplay(&mode) == 0) {
        return false;
    }
#ifdef SDL_INPUT_LINUXEV
    if (!SDL_EVDEV_Init()) {
        SDL_ClearError(); /* sem teclado: o controle do aparelho entra pelo subsistema de joystick */
    }
#endif
    return true;
}

static void TgVideoQuit(SDL_VideoDevice *device) {
#ifdef SDL_INPUT_LINUXEV
    SDL_EVDEV_Quit();
#endif
}

static void TgPumpEvents(SDL_VideoDevice *device) {
#ifdef SDL_INPUT_LINUXEV
    SDL_EVDEV_Poll();
#endif
}

static bool TgSetDisplayMode(SDL_VideoDevice *device, SDL_VideoDisplay *display, SDL_DisplayMode *mode) {
    if (mode->w != display->desktop_mode.w || mode->h != display->desktop_mode.h) {
        return SDL_SetError("tg5040: only the native display mode is supported");
    }
    return true;
}

static bool TgLoadGL(SDL_VideoDevice *device, const char *path) {
    return SDL_EGL_LoadLibrary(device, path, EGL_DEFAULT_DISPLAY, 0);
}

static bool TgCreateWindow(SDL_VideoDevice *device, SDL_Window *window, SDL_PropertiesID props) {
    if (!(window->flags & SDL_WINDOW_OPENGL)) {
        return SDL_SetError("tg5040: requires an OpenGL ES window");
    }
    SDL_VideoDisplay *display = SDL_GetVideoDisplayForWindow(window);
    if (!display) {
        return false;
    }
    if (window->w != display->desktop_mode.w || window->h != display->desktop_mode.h) {
        return SDL_SetError("tg5040: window must match native resolution %dx%d", display->desktop_mode.w, display->desktop_mode.h);
    }
    if ((window->flags & SDL_WINDOW_OPENGL) && !device->egl_data) {
        return SDL_SetError("tg5040: EGL was not loaded");
    }
    window->internal = SDL_calloc(1, sizeof(*window->internal));
    if (!window->internal) {
        return false;
    }
    if (window->flags & SDL_WINDOW_OPENGL) {
        window->internal->egl_surface = SDL_EGL_CreateSurface(device, window, (NativeWindowType)0);
        if (window->internal->egl_surface == EGL_NO_SURFACE) {
            SDL_free(window->internal);
            window->internal = NULL;
            return false;
        }
    }
    window->x = window->y = 0;
    SDL_SetKeyboardFocus(window);
    SDL_SetMouseFocus(window);
    return true;
}

static void TgDestroyWindow(SDL_VideoDevice *device, SDL_Window *window) {
    if (window->internal) {
        if (window->internal->egl_surface != EGL_NO_SURFACE) {
            SDL_EGL_DestroySurface(device, window->internal->egl_surface);
        }
        SDL_free(window->internal);
        window->internal = NULL;
    }
}

static SDL_GLContext TgCreateContext(SDL_VideoDevice *device, SDL_Window *window) {
    return SDL_EGL_CreateContext(device, window->internal->egl_surface);
}

static bool TgMakeCurrent(SDL_VideoDevice *device, SDL_Window *window, SDL_GLContext context) {
    return SDL_EGL_MakeCurrent(device, window ? window->internal->egl_surface : EGL_NO_SURFACE, context);
}

static bool TgSwap(SDL_VideoDevice *device, SDL_Window *window) {
    return SDL_EGL_SwapBuffers(device, window->internal->egl_surface);
}

static void TgDeleteDevice(SDL_VideoDevice *device) {
    SDL_free(device);
}

static SDL_VideoDevice *TgCreateDevice(void) {
    SDL_VideoDevice *device = SDL_calloc(1, sizeof(*device));
    if (!device) {
        return NULL;
    }
    device->device_caps = VIDEO_DEVICE_CAPS_FULLSCREEN_ONLY | VIDEO_DEVICE_CAPS_MODE_SWITCHING_EMULATED;
    device->VideoInit = TgVideoInit;
    device->VideoQuit = TgVideoQuit;
    device->PumpEvents = TgPumpEvents;
    device->SetDisplayMode = TgSetDisplayMode;
    device->CreateSDLWindow = TgCreateWindow;
    device->DestroyWindow = TgDestroyWindow;
    device->GL_LoadLibrary = TgLoadGL;
    device->GL_UnloadLibrary = SDL_EGL_UnloadLibrary;
    device->GL_GetProcAddress = SDL_EGL_GetProcAddressInternal;
    device->GL_CreateContext = TgCreateContext;
    device->GL_DestroyContext = SDL_EGL_DestroyContext;
    device->GL_MakeCurrent = TgMakeCurrent;
    device->GL_SwapWindow = TgSwap;
    device->GL_SetSwapInterval = SDL_EGL_SetSwapInterval;
    device->GL_GetSwapInterval = SDL_EGL_GetSwapInterval;
    device->free = TgDeleteDevice;
    return device;
}

VideoBootStrap PRIVATE_bootstrap = {"tg5040", "TrimUI TG5040 fbdev EGL (PowerVR)", TgCreateDevice, NULL, false};
