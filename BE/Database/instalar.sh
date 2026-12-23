#!/bin/bash
# Crea la base e instala tablas, procedimientos y datos de demostración.
# Lo ejecuta el servicio "instalar" de docker-compose; si la base ya existe solo actualiza los procedimientos.
set -euo pipefail

SERVIDOR="${SERVIDOR:-sql}"
BASE="${BASE:-SemillaDigital}"
CARPETA="$(cd "$(dirname "$0")" && pwd)"
SQLCMD=/opt/mssql-tools18/bin/sqlcmd
[ -x "$SQLCMD" ] || SQLCMD=/opt/mssql-tools/bin/sqlcmd

# -I activa QUOTED_IDENTIFIER: los índices filtrados lo necesitan
ejecutar() { "$SQLCMD" -C -I -b -S "$SERVIDOR" -U sa -P "$SA_PASSWORD" "$@"; }

echo "Esperando a SQL Server..."
for intento in $(seq 1 60); do
  ejecutar -Q "SELECT 1" >/dev/null 2>&1 && break
  [ "$intento" = 60 ] && { echo "SQL Server no respondió."; exit 1; }
  sleep 2
done

ejecutar -Q "IF DB_ID('$BASE') IS NULL CREATE DATABASE [$BASE];"
NUEVA=$(ejecutar -d "$BASE" -h -1 -W -Q "SET NOCOUNT ON; SELECT CASE WHEN OBJECT_ID('dbo.CuentaAcceso') IS NULL THEN 1 ELSE 0 END;" | tr -d '[:space:]')

correr() { echo "  $1"; ejecutar -d "$BASE" -i "$CARPETA/$1"; }

if [ "$NUEVA" = "1" ]; then
  echo "Creando tablas"
  correr Base/01_tablas.sql
fi
correr Base/02_datos_iniciales.sql

echo "Instalando procedimientos"
for archivo in \
  SP_auditoria SP_seguridad SP_gestion_roles SP_gestion_usuarios \
  SP_enviar_declaracion_propiedad SP_obtener_declaraciones_propiedad SP_consulta_dueno \
  SP_cola_asignaciones SP_version_tecnica SP_evidencias_evaluacion SP_resolucion_evaluacion \
  SP_evaluacion_formulario SP_comparacion_evaluacion SP_consulta_externa \
  SP_configuracion_pago SP_configuracion_deducciones SP_plan_aprobado SP_activar_plan_aprobado SP_pago_mensual \
  SP_reporte_ingeniero SP_reporte_financiero SP_bitacora \
  SP_panel_inicio SP_consulta_fincas SP_consulta_planes SP_consulta_configuracion SP_catalogos SP_permisos_rol
do
  correr "StoredProcedures/$archivo.sql"
done

if [ "$NUEVA" = "1" ] && [ "${DATOS_DEMO:-si}" = "si" ]; then
  echo "Cargando datos de demostración"
  correr Base/03_datos_demo.sql
fi
echo "Base $BASE lista."
