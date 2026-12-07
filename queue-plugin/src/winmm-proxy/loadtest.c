#include <windows.h>
#include <stdio.h>

int main(void) {
    HMODULE h;
    DWORD (*time_get_time)(void);
    WCHAR hook[MAX_PATH];
    DWORD n;

    h = LoadLibraryW(L"E:\\github\\melvor2mods\\queue-plugin\\build\\winmm.dll");
    printf("load %p err %lu\n", h, GetLastError());
    if (h == NULL) {
        return 1;
    }

    time_get_time = (DWORD (*)(void))GetProcAddress(h, "timeGetTime");
    if (time_get_time == NULL) {
        printf("timeGetTime %p\n", (void *)time_get_time);
        return 1;
    }
    printf("timeGetTime %p value %lu again %lu\n",
           (void *)time_get_time, time_get_time(), time_get_time());
    n = GetEnvironmentVariableW(L"DOTNET_STARTUP_HOOKS", hook, MAX_PATH);
    printf("hook %lu\n", n);
    if (n > 0) {
        wprintf(L"%ls\n", hook);
    }
    return time_get_time == NULL ? 1 : 0;
}
