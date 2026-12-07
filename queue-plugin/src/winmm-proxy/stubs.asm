EXTERN prepare_and_get:PROC

.code

CloseDriver PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 0
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
CloseDriver ENDP

DefDriverProc PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 1
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
DefDriverProc ENDP

DriverCallback PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 2
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
DriverCallback ENDP

DrvGetModuleHandle PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 3
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
DrvGetModuleHandle ENDP

GetDriverModuleHandle PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 4
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
GetDriverModuleHandle ENDP

OpenDriver PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 5
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
OpenDriver ENDP

PlaySound PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 6
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
PlaySound ENDP

PlaySoundA PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 7
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
PlaySoundA ENDP

PlaySoundW PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 8
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
PlaySoundW ENDP

SendDriverMessage PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 9
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
SendDriverMessage ENDP

WOWAppExit PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 10
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
WOWAppExit ENDP

auxGetDevCapsA PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 11
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
auxGetDevCapsA ENDP

auxGetDevCapsW PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 12
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
auxGetDevCapsW ENDP

auxGetNumDevs PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 13
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
auxGetNumDevs ENDP

auxGetVolume PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 14
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
auxGetVolume ENDP

auxOutMessage PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 15
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
auxOutMessage ENDP

auxSetVolume PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 16
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
auxSetVolume ENDP

joyConfigChanged PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 17
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
joyConfigChanged ENDP

joyGetDevCapsA PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 18
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
joyGetDevCapsA ENDP

joyGetDevCapsW PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 19
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
joyGetDevCapsW ENDP

joyGetNumDevs PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 20
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
joyGetNumDevs ENDP

joyGetPos PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 21
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
joyGetPos ENDP

joyGetPosEx PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 22
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
joyGetPosEx ENDP

joyGetThreshold PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 23
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
joyGetThreshold ENDP

joyReleaseCapture PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 24
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
joyReleaseCapture ENDP

joySetCapture PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 25
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
joySetCapture ENDP

joySetThreshold PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 26
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
joySetThreshold ENDP

mciDriverNotify PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 27
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mciDriverNotify ENDP

mciDriverYield PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 28
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mciDriverYield ENDP

mciExecute PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 29
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mciExecute ENDP

mciFreeCommandResource PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 30
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mciFreeCommandResource ENDP

mciGetCreatorTask PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 31
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mciGetCreatorTask ENDP

mciGetDeviceIDA PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 32
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mciGetDeviceIDA ENDP

mciGetDeviceIDFromElementIDA PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 33
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mciGetDeviceIDFromElementIDA ENDP

mciGetDeviceIDFromElementIDW PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 34
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mciGetDeviceIDFromElementIDW ENDP

mciGetDeviceIDW PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 35
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mciGetDeviceIDW ENDP

mciGetDriverData PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 36
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mciGetDriverData ENDP

mciGetErrorStringA PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 37
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mciGetErrorStringA ENDP

mciGetErrorStringW PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 38
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mciGetErrorStringW ENDP

mciGetYieldProc PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 39
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mciGetYieldProc ENDP

mciLoadCommandResource PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 40
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mciLoadCommandResource ENDP

mciSendCommandA PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 41
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mciSendCommandA ENDP

mciSendCommandW PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 42
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mciSendCommandW ENDP

mciSendStringA PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 43
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mciSendStringA ENDP

mciSendStringW PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 44
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mciSendStringW ENDP

mciSetDriverData PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 45
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mciSetDriverData ENDP

mciSetYieldProc PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 46
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mciSetYieldProc ENDP

midiConnect PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 47
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiConnect ENDP

midiDisconnect PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 48
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiDisconnect ENDP

midiInAddBuffer PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 49
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiInAddBuffer ENDP

midiInClose PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 50
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiInClose ENDP

midiInGetDevCapsA PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 51
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiInGetDevCapsA ENDP

midiInGetDevCapsW PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 52
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiInGetDevCapsW ENDP

midiInGetErrorTextA PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 53
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiInGetErrorTextA ENDP

midiInGetErrorTextW PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 54
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiInGetErrorTextW ENDP

midiInGetID PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 55
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiInGetID ENDP

midiInGetNumDevs PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 56
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiInGetNumDevs ENDP

midiInMessage PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 57
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiInMessage ENDP

midiInOpen PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 58
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiInOpen ENDP

midiInPrepareHeader PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 59
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiInPrepareHeader ENDP

midiInReset PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 60
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiInReset ENDP

midiInStart PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 61
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiInStart ENDP

midiInStop PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 62
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiInStop ENDP

midiInUnprepareHeader PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 63
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiInUnprepareHeader ENDP

midiOutCacheDrumPatches PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 64
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiOutCacheDrumPatches ENDP

midiOutCachePatches PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 65
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiOutCachePatches ENDP

midiOutClose PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 66
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiOutClose ENDP

midiOutGetDevCapsA PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 67
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiOutGetDevCapsA ENDP

midiOutGetDevCapsW PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 68
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiOutGetDevCapsW ENDP

midiOutGetErrorTextA PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 69
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiOutGetErrorTextA ENDP

midiOutGetErrorTextW PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 70
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiOutGetErrorTextW ENDP

midiOutGetID PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 71
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiOutGetID ENDP

midiOutGetNumDevs PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 72
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiOutGetNumDevs ENDP

midiOutGetVolume PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 73
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiOutGetVolume ENDP

midiOutLongMsg PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 74
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiOutLongMsg ENDP

midiOutMessage PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 75
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiOutMessage ENDP

midiOutOpen PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 76
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiOutOpen ENDP

midiOutPrepareHeader PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 77
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiOutPrepareHeader ENDP

midiOutReset PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 78
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiOutReset ENDP

midiOutSetVolume PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 79
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiOutSetVolume ENDP

midiOutShortMsg PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 80
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiOutShortMsg ENDP

midiOutUnprepareHeader PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 81
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiOutUnprepareHeader ENDP

midiStreamClose PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 82
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiStreamClose ENDP

midiStreamOpen PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 83
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiStreamOpen ENDP

midiStreamOut PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 84
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiStreamOut ENDP

midiStreamPause PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 85
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiStreamPause ENDP

midiStreamPosition PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 86
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiStreamPosition ENDP

midiStreamProperty PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 87
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiStreamProperty ENDP

midiStreamRestart PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 88
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiStreamRestart ENDP

midiStreamStop PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 89
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
midiStreamStop ENDP

mixerClose PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 90
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mixerClose ENDP

mixerGetControlDetailsA PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 91
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mixerGetControlDetailsA ENDP

mixerGetControlDetailsW PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 92
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mixerGetControlDetailsW ENDP

mixerGetDevCapsA PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 93
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mixerGetDevCapsA ENDP

mixerGetDevCapsW PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 94
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mixerGetDevCapsW ENDP

mixerGetID PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 95
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mixerGetID ENDP

mixerGetLineControlsA PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 96
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mixerGetLineControlsA ENDP

mixerGetLineControlsW PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 97
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mixerGetLineControlsW ENDP

mixerGetLineInfoA PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 98
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mixerGetLineInfoA ENDP

mixerGetLineInfoW PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 99
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mixerGetLineInfoW ENDP

mixerGetNumDevs PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 100
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mixerGetNumDevs ENDP

mixerMessage PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 101
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mixerMessage ENDP

mixerOpen PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 102
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mixerOpen ENDP

mixerSetControlDetails PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 103
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mixerSetControlDetails ENDP

mmDrvInstall PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 104
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mmDrvInstall ENDP

mmGetCurrentTask PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 105
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mmGetCurrentTask ENDP

mmTaskBlock PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 106
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mmTaskBlock ENDP

mmTaskCreate PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 107
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mmTaskCreate ENDP

mmTaskSignal PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 108
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mmTaskSignal ENDP

mmTaskYield PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 109
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mmTaskYield ENDP

mmioAdvance PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 110
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mmioAdvance ENDP

mmioAscend PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 111
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mmioAscend ENDP

mmioClose PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 112
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mmioClose ENDP

mmioCreateChunk PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 113
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mmioCreateChunk ENDP

mmioDescend PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 114
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mmioDescend ENDP

mmioFlush PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 115
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mmioFlush ENDP

mmioGetInfo PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 116
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mmioGetInfo ENDP

mmioInstallIOProcA PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 117
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mmioInstallIOProcA ENDP

mmioInstallIOProcW PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 118
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mmioInstallIOProcW ENDP

mmioOpenA PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 119
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mmioOpenA ENDP

mmioOpenW PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 120
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mmioOpenW ENDP

mmioRead PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 121
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mmioRead ENDP

mmioRenameA PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 122
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mmioRenameA ENDP

mmioRenameW PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 123
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mmioRenameW ENDP

mmioSeek PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 124
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mmioSeek ENDP

mmioSendMessage PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 125
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mmioSendMessage ENDP

mmioSetBuffer PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 126
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mmioSetBuffer ENDP

mmioSetInfo PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 127
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mmioSetInfo ENDP

mmioStringToFOURCCA PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 128
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mmioStringToFOURCCA ENDP

mmioStringToFOURCCW PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 129
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mmioStringToFOURCCW ENDP

mmioWrite PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 130
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mmioWrite ENDP

mmsystemGetVersion PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 131
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
mmsystemGetVersion ENDP

sndPlaySoundA PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 132
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
sndPlaySoundA ENDP

sndPlaySoundW PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 133
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
sndPlaySoundW ENDP

timeBeginPeriod PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 134
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
timeBeginPeriod ENDP

timeEndPeriod PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 135
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
timeEndPeriod ENDP

timeGetDevCaps PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 136
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
timeGetDevCaps ENDP

timeGetSystemTime PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 137
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
timeGetSystemTime ENDP

timeGetTime PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 138
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
timeGetTime ENDP

timeKillEvent PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 139
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
timeKillEvent ENDP

timeSetEvent PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 140
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
timeSetEvent ENDP

waveInAddBuffer PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 141
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveInAddBuffer ENDP

waveInClose PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 142
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveInClose ENDP

waveInGetDevCapsA PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 143
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveInGetDevCapsA ENDP

waveInGetDevCapsW PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 144
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveInGetDevCapsW ENDP

waveInGetErrorTextA PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 145
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveInGetErrorTextA ENDP

waveInGetErrorTextW PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 146
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveInGetErrorTextW ENDP

waveInGetID PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 147
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveInGetID ENDP

waveInGetNumDevs PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 148
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveInGetNumDevs ENDP

waveInGetPosition PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 149
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveInGetPosition ENDP

waveInMessage PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 150
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveInMessage ENDP

waveInOpen PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 151
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveInOpen ENDP

waveInPrepareHeader PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 152
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveInPrepareHeader ENDP

waveInReset PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 153
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveInReset ENDP

waveInStart PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 154
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveInStart ENDP

waveInStop PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 155
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveInStop ENDP

waveInUnprepareHeader PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 156
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveInUnprepareHeader ENDP

waveOutBreakLoop PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 157
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveOutBreakLoop ENDP

waveOutClose PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 158
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveOutClose ENDP

waveOutGetDevCapsA PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 159
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveOutGetDevCapsA ENDP

waveOutGetDevCapsW PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 160
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveOutGetDevCapsW ENDP

waveOutGetErrorTextA PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 161
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveOutGetErrorTextA ENDP

waveOutGetErrorTextW PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 162
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveOutGetErrorTextW ENDP

waveOutGetID PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 163
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveOutGetID ENDP

waveOutGetNumDevs PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 164
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveOutGetNumDevs ENDP

waveOutGetPitch PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 165
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveOutGetPitch ENDP

waveOutGetPlaybackRate PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 166
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveOutGetPlaybackRate ENDP

waveOutGetPosition PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 167
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveOutGetPosition ENDP

waveOutGetVolume PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 168
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveOutGetVolume ENDP

waveOutMessage PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 169
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveOutMessage ENDP

waveOutOpen PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 170
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveOutOpen ENDP

waveOutPause PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 171
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveOutPause ENDP

waveOutPrepareHeader PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 172
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveOutPrepareHeader ENDP

waveOutReset PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 173
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveOutReset ENDP

waveOutRestart PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 174
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveOutRestart ENDP

waveOutSetPitch PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 175
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveOutSetPitch ENDP

waveOutSetPlaybackRate PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 176
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveOutSetPlaybackRate ENDP

waveOutSetVolume PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 177
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveOutSetVolume ENDP

waveOutUnprepareHeader PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 178
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveOutUnprepareHeader ENDP

waveOutWrite PROC FRAME
    push rcx
    .pushreg rcx
    push rdx
    .pushreg rdx
    push r8
    .pushreg r8
    push r9
    .pushreg r9
    sub rsp, 28h
    .allocstack 28h
    .endprolog
    mov ecx, 179
    call prepare_and_get
    test rax, rax
    jz @F
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    jmp rax
@@:
    add rsp, 28h
    pop r9
    pop r8
    pop rdx
    pop rcx
    xor eax, eax
    ret
waveOutWrite ENDP

END
