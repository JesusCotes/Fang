EXTERNAL quest_state(id)
EXTERNAL has_flag(id)

{ quest_state("ruta_corredor_prueba") == 2:
    El corredor está despejado. Te has ganado la insignia.
    -> END
}
{ quest_state("ruta_corredor_prueba") == 1:
    Activa la placa, derrota a Magus y visita la salida marcada. Consulta el diario con J.
    -> END
}
Necesito que compruebes el corredor.
+ [Aceptar la exploración]
    Te daré una insignia cuando termines. # quest:start:ruta_corredor_prueba
    -> END
+ [Ahora no]
    Estaré aquí.
    -> END
