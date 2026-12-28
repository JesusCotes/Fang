EXTERNAL has_flag(id)

{ has_flag("mensaje_entregado"):
    Gracias por entregar el mensaje.
    -> END
}
{ has_flag("guardia_avisado") && has_flag("door:puerta_guardia"):
    Has abierto la puerta. Lleva este mensaje al salón del trono. # flag:mensaje_entregado # talk:guardia
    -> END
}
{ has_flag("guardia_avisado"):
    Busca la llave y abre la puerta. Te esperaré aquí.
    -> END
}
Necesito que encuentres la llave y abras la puerta del corredor.
+ [Aceptar el encargo]
    La llave está cerca. Vuelve cuando abras la puerta. # flag:guardia_avisado # quest:start:mensaje_guardia
    -> END
+ [Preguntar primero]
    Hay movimiento en los corredores. Necesitamos avisar al rey.
    -> END
+ [Ahora no]
    Estaré aquí si cambias de opinión.
    -> END
