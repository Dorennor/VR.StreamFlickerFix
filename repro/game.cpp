// Plays the game's part: a fullscreen D3D11 flip-model window that draws its frame number as 20 black/white blocks.
// usage: game.exe [seconds=8] [fps=120, 0 = unlimited] [windowed=0|1] [buffers=3] [monitor=0]
#include <windows.h>
#include <d3d11_1.h>
#include <dxgi1_6.h>
#include "monitor.h"
#include <cstdio>
#include <cstdlib>
#pragma comment(lib, "d3d11")
#pragma comment(lib, "dxgi")
#pragma comment(lib, "user32")
#pragma comment(lib, "winmm")
int main(int c, char** v)
{
    int seconds = c > 1 ? atoi(v[1]) : 8, fps = c > 2 ? atoi(v[2]) : 120, windowed = c > 3 ? atoi(v[3]) : 0, buffers = c > 4 ? atoi(v[4]) : 3, monitor = c > 5 ? atoi(v[5]) : 0;
    timeBeginPeriod(1);
    SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
    WNDCLASSW wc = {}; wc.lpfnWndProc = DefWindowProcW; wc.lpszClassName = L"StreamFlickerTest"; wc.hCursor = LoadCursorW(nullptr, (LPCWSTR)IDC_ARROW);
    RegisterClassW(&wc);
    IDXGIFactory5* f; CreateDXGIFactory2(0, IID_PPV_ARGS(&f));
    IDXGIAdapter1* use; IDXGIOutput* out; DXGI_OUTPUT_DESC od;
    if (!FindMonitor(f, monitor, &use, &out, &od)) { printf("no monitor %d\n", monitor); return 1; }
    RECT m = od.DesktopCoordinates; int W = m.right - m.left, H = m.bottom - m.top;
    HWND w = CreateWindowExW(0, wc.lpszClassName, L"Stream flicker test", (windowed ? WS_OVERLAPPEDWINDOW : WS_POPUP) | WS_VISIBLE, m.left, m.top, W, windowed ? H - 100 : H, 0, 0, 0, 0);
    keybd_event(VK_MENU, 0, 0, 0); SetForegroundWindow(w); keybd_event(VK_MENU, 0, KEYEVENTF_KEYUP, 0);
    ShowCursor(FALSE);
    DXGI_ADAPTER_DESC1 ad; use->GetDesc1(&ad); printf("game: %ls %dx%d\n", ad.Description, W, H);
    ID3D11Device* dev; ID3D11DeviceContext* ctx; ID3D11DeviceContext1* ctx1;
    if (FAILED(D3D11CreateDevice(use, D3D_DRIVER_TYPE_UNKNOWN, nullptr, 0, nullptr, 0, D3D11_SDK_VERSION, &dev, nullptr, &ctx))) return 1;
    ctx->QueryInterface(&ctx1);
    RECT cr; GetClientRect(w, &cr);
    DXGI_SWAP_CHAIN_DESC1 d = {}; d.Width = cr.right; d.Height = cr.bottom; d.Format = DXGI_FORMAT_R8G8B8A8_UNORM; d.SampleDesc.Count = 1;
    d.BufferUsage = DXGI_USAGE_RENDER_TARGET_OUTPUT; d.BufferCount = buffers; d.SwapEffect = DXGI_SWAP_EFFECT_FLIP_DISCARD; d.Flags = DXGI_SWAP_CHAIN_FLAG_ALLOW_TEARING;
    IDXGISwapChain1* sc; IDXGISwapChain3* sc3;
    if (FAILED(f->CreateSwapChainForHwnd(dev, w, &d, nullptr, nullptr, &sc))) return 1;
    sc->QueryInterface(&sc3);
    ID3D11RenderTargetView* rt[8] = {};
    LARGE_INTEGER q, freq; QueryPerformanceFrequency(&freq); QueryPerformanceCounter(&q);
    LONGLONG start = q.QuadPart, next = start;
    unsigned n = 1;
    for (; (q.QuadPart - start) / freq.QuadPart < seconds; n++)
    {
        MSG msg; while (PeekMessageW(&msg, 0, 0, 0, PM_REMOVE)) DispatchMessageW(&msg);
        // D3D11 always renders to buffer 0.
        if (!rt[0]) { ID3D11Texture2D* t; sc->GetBuffer(0, IID_PPV_ARGS(&t)); dev->CreateRenderTargetView(t, nullptr, &rt[0]); t->Release(); }
        float grey[4] = { .3f, .35f, .4f, 1 }, on[4] = { 1, 1, 1, 1 }, off[4] = { 0, 0, 0, 1 };
        ctx->ClearRenderTargetView(rt[0], grey);
        for (int b = 0; b < 20; b++)
        {
            RECT r = { 100 + b * 80, 400, 180 + b * 80, 500 };
            ctx1->ClearView(rt[0], (n >> b) & 1 ? on : off, &r, 1);
        }
        sc->Present(0, DXGI_PRESENT_ALLOW_TEARING);
        if (fps) { next += freq.QuadPart / fps; do { QueryPerformanceCounter(&q); if (next - q.QuadPart > freq.QuadPart / 500) Sleep(1); } while (q.QuadPart < next); }
        QueryPerformanceCounter(&q);
    }
    printf("game: %u frames\n", n);
}
