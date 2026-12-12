sub rsp,0x28
mov rcx,0x{0:X2}		;EquipInventoryData
mov edx,0x{1:X2}		;Inventory slot
mov r8d,0x{2:X2}		;Quantity
mov rax,0x{3:X2}		;SetItemQuantity function
call rax
add rsp,0x28
ret
