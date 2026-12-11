sub rsp,0x28
mov rcx,0x{0:X2}		;EquipGameData or EquipInventoryData
mov edx,0x{1:X2}		;Inventory slot
mov r8d,0x1				;Release GaItem
mov r9d,0x1				;Refresh quick slot selection (EquipGameData only)
mov rax,0x{2:X2}		;RemoveItem function
call rax
add rsp,0x28
ret
