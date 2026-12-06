// ============================================================
// FERRETERÍA JOEL — AUDITORÍA Y BAJA LÓGICA DE PROVEEDORES
// Base de datos: bdproveedores (MongoDB 7)
//
// El microservicio aplica este backfill automáticamente al iniciar.
// Este script permite ejecutarlo manualmente y verificar el resultado.
//
// Auditoría NUMÉRICA: usuarioCreacion / usuarioModificacion /
// usuarioBaja guardan el IdEmpleado de la sesión actual (INT), no el
// nombre de usuario. Los documentos antiguos que todavía tengan el
// nombre de usuario en texto se convierten con el mapa de ids.
//
// Ejecutar:
//   docker cp Scripts/05-proveedores-auditoria-mongo.js ferreteria-mongo-proveedores:/tmp/05.js
//   docker exec ferreteria-mongo-proveedores mongosh --file /tmp/05.js
// ============================================================

db = db.getSiblingDB('bdproveedores');
const ahora = new Date();

// Mapa de usuarios sembrados históricamente (bdusuarios.empleado).
const idsPorUsuario = {
  jrios: 1,
  mlopez: 2,
  cmendoza: 3,
  agutierrez: 4,
  lfernandez: 5,
  sramirez: 6,
  dtorres: 7,
  lvargas: 8,
  pcastillo: 9,
  erojas: 10
};

function convertirIdEmpleado(valor) {
  if (valor === null || valor === undefined) return null;
  if (typeof valor === 'number') return valor;
  const limpio = String(valor).trim().toLowerCase();
  if (limpio === '') return null;
  if (/^\d+$/.test(limpio)) return parseInt(limpio, 10);
  return Object.prototype.hasOwnProperty.call(idsPorUsuario, limpio)
    ? idsPorUsuario[limpio]
    : null;
}

const resultado = {
  estado: db.proveedores.updateMany(
    { estado: { $exists: false } },
    { $set: { estado: true } }
  ).modifiedCount,
  fechaCreacion: db.proveedores.updateMany(
    { fechaCreacion: { $exists: false } },
    { $set: { fechaCreacion: ahora } }
  ).modifiedCount,
  usuarioCreacionFaltante: db.proveedores.updateMany(
    { usuarioCreacion: { $exists: false } },
    { $set: { usuarioCreacion: 1 } }
  ).modifiedCount
};

// Conversión de auditoría heredada en texto -> id numérico.
const camposAuditoria = ['usuarioCreacion', 'usuarioModificacion', 'usuarioBaja'];
let convertidos = 0;

db.proveedores.find({}).forEach((documento) => {
  const cambios = {};
  let hayCambios = false;

  camposAuditoria.forEach((campo) => {
    if (Object.prototype.hasOwnProperty.call(documento, campo)
        && typeof documento[campo] === 'string') {
      cambios[campo] = convertirIdEmpleado(documento[campo]);
      hayCambios = true;
    }
  });

  if (hayCambios) {
    db.proveedores.updateOne({ _id: documento._id }, { $set: cambios });
    convertidos += 1;
  }
});

print('Documentos actualizados: ' + JSON.stringify(resultado));
print('Auditorías texto->id convertidas: ' + convertidos);
print('Total proveedores: ' + db.proveedores.countDocuments({}));
printjson(db.proveedores.find(
  {},
  {
    razonSocial: 1,
    estado: 1,
    fechaCreacion: 1,
    usuarioCreacion: 1,
    fechaModificacion: 1,
    usuarioModificacion: 1,
    fechaBaja: 1,
    usuarioBaja: 1
  }
).toArray());
