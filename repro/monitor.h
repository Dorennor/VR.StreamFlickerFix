#pragma once
#include <windows.h>
#include <dxgi1_6.h>
// The monitor to use: 0 = primary, 1.. = the others in DXGI order.
static bool FindMonitor(IDXGIFactory1* factory, int wanted, IDXGIAdapter1** adapter, IDXGIOutput** output, DXGI_OUTPUT_DESC* desc)
{
    int other = 0;
    IDXGIAdapter1* a;
    for (UINT i = 0; factory->EnumAdapters1(i, &a) == S_OK; i++)
    {
        IDXGIOutput* o;
        for (UINT j = 0; a->EnumOutputs(j, &o) == S_OK; j++)
        {
            o->GetDesc(desc);
            bool primary = !desc->DesktopCoordinates.left && !desc->DesktopCoordinates.top;
            int index = primary ? 0 : ++other;
            if (index == wanted) { *adapter = a; *output = o; return true; }
            o->Release();
        }
        a->Release();
    }
    return false;
}
