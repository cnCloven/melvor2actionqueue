#include <windows.h>
#include <stdio.h>

int main(void) {
    WCHAR pa[MAX_PATH];
    WCHAR pb[MAX_PATH];
    HMODULE a;
    HMODULE b;

    a = LoadLibraryW(L"E:\\github\\melvor2mods\\queue-plugin\\build\\winmm.dll");
    b = LoadLibraryW(L"C:\\Windows\\System32\\winmm.dll");
    pa[0] = 0;
    pb[0] = 0;
    GetModuleFileNameW(a, pa, MAX_PATH);
    GetModuleFileNameW(b, pb, MAX_PATH);
    wprintf(L"a %p %ls\n", a, pa);
    wprintf(L"b %p %ls\n", b, pb);
    wprintf(L"same %d\n", a == b);
    return (a == NULL || b == NULL) ? 1 : (a == b ? 2 : 0);
}
