sub rsp,0x48
mov dword ptr [rsp+0x30],0x{4:X2}    ;The entity ID of the point to arrive at
lea rax,[rsp+0x30]
mov [rsp+0x20],rax                   ;Fifth argument: a pointer to that ID
mov ecx,0x{0:X2}                     ;The map: area
mov edx,0x{1:X2}                     ;block
mov r8d,0x{2:X2}                     ;region
mov r9d,0x{3:X2}                     ;index
call 0x{5:X2}                        ;The warp the game's own event scripts use
add rsp,0x48
ret