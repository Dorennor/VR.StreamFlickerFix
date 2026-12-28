// The fix prototype: a tiny topmost window over the corner of the primary monitor.
// usage: cover.exe [seconds=6] [size=4] [alpha=1]
#include <windows.h>
#include <cstdlib>
#pragma comment(lib, "user32")
#pragma comment(lib, "gdi32")
int main(int c, char** v)
{
    int seconds = c > 1 ? atoi(v[1]) : 6, size = c > 2 ? atoi(v[2]) : 4, alpha = c > 3 ? atoi(v[3]) : 1;
    SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
    WNDCLASSW wc = {}; wc.lpfnWndProc = DefWindowProcW; wc.lpszClassName = L"StreamCover"; wc.hbrBackground = (HBRUSH)GetStockObject(BLACK_BRUSH);
    RegisterClassW(&wc);
    HWND w = CreateWindowExW(WS_EX_TOPMOST | WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW, wc.lpszClassName, L"", WS_POPUP, 0, 0, 1, 1, 0, 0, 0, 0);
    SetLayeredWindowAttributes(w, 0, (BYTE)alpha, LWA_ALPHA);
    SetWindowPos(w, HWND_TOPMOST, GetSystemMetrics(SM_CXSCREEN) - size, GetSystemMetrics(SM_CYSCREEN) - size, size, size, SWP_NOACTIVATE | SWP_SHOWWINDOW);
    SetTimer(w, 1, seconds * 1000, nullptr);
    MSG m; while (GetMessageW(&m, 0, 0, 0)) { if (m.message == WM_TIMER) break; DispatchMessageW(&m); }
}
