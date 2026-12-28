EXTERNAL quest_state(id)
EXTERNAL has_flag(id)

{ quest_state("ruta_corredor") == 2:
    El corredor está despejado. Te has ganado la insignia.
    -> END
}
{ quest_state("ruta_corredor") == 1:
    Usa la llave en la entrada, activa la placa del corredor y despeja el camino hasta la sala. Consulta el diario con J.
    -> END
}
El camino al salón está cerrado. Hay una llave cerca de la entrada y una placa en el corredor. ¿Puedes despejar la ruta hasta la sala?
+ [Aceptar la exploración]
    Te daré una insignia cuando termines. # quest:start:ruta_corredor
    -> END
+ [Ahora no]
    Estaré aquí.
    -> END
