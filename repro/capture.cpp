// Captures the monitor like a streaming app and reads the frame number drawn by game.exe.
// A number lower than one already seen = a stale frame.
// usage: capture.exe wgc|dda [seconds=5] [buffers=2] [hold ms=0] [monitor=0] [swap chain buffers of the game=3]
#include <windows.h>
#include <d3d11.h>
#include <dxgi1_6.h>
#include "monitor.h"
#include <cstdio>
#include <cstdlib>
#include <map>
#include <string>
#include <winrt/Windows.Foundation.h>
#include <winrt/Windows.Graphics.Capture.h>
#include <winrt/Windows.Graphics.DirectX.Direct3D11.h>
#include <windows.graphics.capture.interop.h>
#include <windows.graphics.directx.direct3d11.interop.h>
#pragma comment(lib, "d3d11")
#pragma comment(lib, "dxgi")
#pragma comment(lib, "user32")
#pragma comment(lib, "windowsapp")
using namespace winrt;
namespace gc = winrt::Windows::Graphics::Capture;
namespace gd = winrt::Windows::Graphics::DirectX;
com_ptr<ID3D11Device> dev; com_ptr<ID3D11DeviceContext> ctx; com_ptr<ID3D11Texture2D> staging;
int frames, stale, unreadable; unsigned top; std::map<unsigned, int> staleIds; std::string track;
int gameBuffers = 3, live[16];   // new frames per swap chain buffer (frame number modulo buffer count)
int Read(ID3D11Texture2D* t)
{
    D3D11_TEXTURE2D_DESC d; t->GetDesc(&d);
    if (!staging)
    {
        D3D11_TEXTURE2D_DESC s = d; s.Width = 1700; s.Height = 1; s.MipLevels = 1; s.ArraySize = 1; s.SampleDesc = { 1, 0 }; s.Usage = D3D11_USAGE_STAGING; s.BindFlags = 0; s.CPUAccessFlags = D3D11_CPU_ACCESS_READ; s.MiscFlags = 0;
        check_hresult(dev->CreateTexture2D(&s, nullptr, staging.put())); printf("format %d %ux%u\n", d.Format, d.Width, d.Height);
    }
    D3D11_BOX b = { 0, 450, 0, 1700, 451, 1 }; ctx->CopySubresourceRegion(staging.get(), 0, 0, 0, 0, t, 0, &b);
    D3D11_MAPPED_SUBRESOURCE m; check_hresult(ctx->Map(staging.get(), 0, D3D11_MAP_READ, 0, &m));
    unsigned n = 0; bool bad = false; int bpp = d.Format == DXGI_FORMAT_R16G16B16A16_FLOAT ? 8 : 4;
    for (int i = 0; i < 20; i++)
    {
        BYTE* p = (BYTE*)m.pData + (140 + i * 80) * bpp; int g = p[1];
        if (bpp == 8) { int e = p[3]; g = e >= 0x38 ? 255 : (e < 0x20 ? 0 : 128); }
        if (g > 170) n |= 1u << i; else if (g > 60) bad = true;
    }
    ctx->Unmap(staging.get(), 0); return bad || !n ? -1 : (int)n;
}
void Count(int n)
{
    frames++;
    if (n < 0) { unreadable++; track += '?'; }
    else if ((unsigned)n < top) { stale++; staleIds[n]++; track += 'x'; }
    else { if ((unsigned)n > top) live[n % gameBuffers]++; top = n; track += '.'; }
}
int main(int c, char** v)
{
    std::string mode = c > 1 ? v[1] : "wgc"; int seconds = c > 2 ? atoi(v[2]) : 5, buffers = c > 3 ? atoi(v[3]) : 2, hold = c > 4 ? atoi(v[4]) : 0, monitor = c > 5 ? atoi(v[5]) : 0; gameBuffers = c > 6 ? atoi(v[6]) : 3;
    init_apartment(); SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
    com_ptr<IDXGIFactory1> f; CreateDXGIFactory1(IID_PPV_ARGS(f.put()));
    com_ptr<IDXGIAdapter1> use; com_ptr<IDXGIOutput> out; DXGI_OUTPUT_DESC od;
    if (!FindMonitor(f.get(), monitor, use.put(), out.put(), &od)) { printf("no monitor %d\n", monitor); return 1; }
    DXGI_ADAPTER_DESC1 ad; use->GetDesc1(&ad); printf("capturing %ls on %ls\n", od.DeviceName, ad.Description);
    check_hresult(D3D11CreateDevice(use.get(), D3D_DRIVER_TYPE_UNKNOWN, nullptr, D3D11_CREATE_DEVICE_BGRA_SUPPORT, nullptr, 0, D3D11_SDK_VERSION, dev.put(), nullptr, ctx.put()));
    ULONGLONG end = GetTickCount64() + seconds * 1000ull;
    if (mode == "dda")
    {
        com_ptr<IDXGIOutputDuplication> dup; check_hresult(out.as<IDXGIOutput1>()->DuplicateOutput(dev.get(), dup.put()));
        while (GetTickCount64() < end)
        {
            DXGI_OUTDUPL_FRAME_INFO i; com_ptr<IDXGIResource> r; HRESULT hr = dup->AcquireNextFrame(100, &i, r.put());
            if (hr == DXGI_ERROR_ACCESS_LOST) { dup = nullptr; Sleep(50); out.as<IDXGIOutput1>()->DuplicateOutput(dev.get(), dup.put()); track += 'L'; if (!dup) break; continue; }
            if (FAILED(hr)) continue;
            if (i.LastPresentTime.QuadPart) Count(Read(r.as<ID3D11Texture2D>().get()));
            if (hold) Sleep(hold);
            dup->ReleaseFrame();
        }
    }
    else
    {
        com_ptr<::IInspectable> insp; check_hresult(CreateDirect3D11DeviceFromDXGIDevice(dev.as<IDXGIDevice>().get(), insp.put()));
        auto wd = insp.as<gd::Direct3D11::IDirect3DDevice>();
        gc::GraphicsCaptureItem item{ nullptr }; auto interop = get_activation_factory<gc::GraphicsCaptureItem, IGraphicsCaptureItemInterop>();
        check_hresult(interop->CreateForMonitor(od.Monitor, guid_of<gc::GraphicsCaptureItem>(), put_abi(item)));
        auto pool = gc::Direct3D11CaptureFramePool::CreateFreeThreaded(wd, gd::DirectXPixelFormat::B8G8R8A8UIntNormalized, buffers, item.Size());
        auto s = pool.CreateCaptureSession(item); s.IsBorderRequired(false); s.IsCursorCaptureEnabled(true); // like Discord; the yellow border itself would force Composed
        s.StartCapture();
        while (GetTickCount64() < end)
        {
            auto fr = pool.TryGetNextFrame(); if (!fr) { Sleep(1); continue; }
            com_ptr<ID3D11Texture2D> t; check_hresult(fr.Surface().as<::Windows::Graphics::DirectX::Direct3D11::IDirect3DDxgiInterfaceAccess>()->GetInterface(IID_PPV_ARGS(t.put())));
            Count(Read(t.get())); if (hold) Sleep(hold); fr.Close();
        }
        s.Close(); pool.Close();
    }
    printf("%s: %d frames, %d STALE, %d unreadable, %zu different stale images\n", mode.c_str(), frames, stale, unreadable, staleIds.size());
    printf("  new frames by swap chain buffer:"); for (int i = 0; i < gameBuffers; i++) printf(" %d", live[i]); printf("\n");
    int k = 0; for (auto& [id, cnt] : staleIds) if (k++ < 5) printf("  stale frame number %u seen %d times\n", id, cnt);
    printf("%s\n", track.substr(0, 240).c_str());
}
