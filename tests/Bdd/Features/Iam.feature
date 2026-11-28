@bdd @iam
Feature: Ocho funcionalidades de IAM
  Escenarios aislados sin dependencias de infraestructura externa.

  # POST /api/iam/auth/register
  @function_1 @http
  Scenario Outline: Registro de usuario y rechazo de correo duplicado
    Given la funcionalidad "registro" en el contexto "<contexto>"
    When ejecuto la funcionalidad
    Then el resultado es "<resultado>"
    And se verifica el contrato y las interacciones

    Examples:
      | contexto | resultado |
      | correo disponible | 200 |
      | correo ya registrado | 400 |

  # POST /api/iam/auth/login
  @function_2 @http
  Scenario Outline: Inicio de sesion y rechazo de contrasena incorrecta
    Given la funcionalidad "login" en el contexto "<contexto>"
    When ejecuto la funcionalidad
    Then el resultado es "<resultado>"
    And se verifica el contrato y las interacciones

    Examples:
      | contexto | resultado |
      | contrasena correcta | 200 |
      | contrasena incorrecta | 401 |

  # DELETE /api/iam/auth
  @function_3 @http
  Scenario Outline: Solicitud de eliminacion con verificacion de contrasena
    Given la funcionalidad "solicitud-eliminacion" en el contexto "<contexto>"
    When ejecuto la funcionalidad
    Then el resultado es "<resultado>"
    And se verifica el contrato y las interacciones

    Examples:
      | contexto | resultado |
      | contrasena de eliminacion correcta | 202 |
      | contrasena de eliminacion incorrecta | 400 |

  # GET /api/iam/auth/account-deletion
  @function_4 @http
  Scenario Outline: Consulta de solicitud existente o ausente
    Given la funcionalidad "estado-eliminacion" en el contexto "<contexto>"
    When ejecuto la funcionalidad
    Then el resultado es "<resultado>"
    And se verifica el contrato y las interacciones

    Examples:
      | contexto | resultado |
      | solicitud existente | 200 |
      | solicitud ausente | 404 |

  # GET /api/iam/users/{userId}
  @function_5 @http
  Scenario Outline: Consulta de perfil sin exponer el hash
    Given la funcionalidad "consulta-usuario" en el contexto "<contexto>"
    When ejecuto la funcionalidad
    Then el resultado es "<resultado>"
    And se verifica el contrato y las interacciones

    Examples:
      | contexto | resultado |
      | usuario existente | 200 |
      | usuario inexistente | 404 |

  # GET /internal/iam/users/{userId}/notification-recipient
  @function_6 @http
  Scenario Outline: Consulta interna con datos minimos de contacto
    Given la funcionalidad "destinatario-interno" en el contexto "<contexto>"
    When ejecuto la funcionalidad
    Then el resultado es "<resultado>"
    And se verifica el contrato y las interacciones

    Examples:
      | contexto | resultado |
      | destinatario existente | 200 |
      | destinatario inexistente | 404 |

  # POST /api/iam/auth/register
  @function_7 @http
  Scenario Outline: Normalizacion de datos y rechazo de email mal formado
    Given la funcionalidad "normalizacion-registro" en el contexto "<contexto>"
    When ejecuto la funcionalidad
    Then el resultado es "<resultado>"
    And se verifica el contrato y las interacciones

    Examples:
      | contexto | resultado |
      | email en mayusculas y nombres con espacios | 200 |
      | email con formato invalido | 400 |

  # DELETE /api/iam/auth
  @function_8 @http
  Scenario Outline: Repeticion de solicitud sin escrituras ni eventos duplicados
    Given la funcionalidad "solicitud-idempotente" en el contexto "<contexto>"
    When ejecuto la funcionalidad
    Then el resultado es "<resultado>"
    And se verifica el contrato y las interacciones

    Examples:
      | contexto | resultado |
      | solicitud previa y contrasena correcta | 202 |
      | solicitud previa y contrasena incorrecta | 400 |

