@echo off
set MYSQL_PWD=usuarios_root_2026

echo Ejecutando 01-usuarios.sql...
"C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql" -uroot -pusuarios_root_2026 < C:\Users\omkrf\Desktop\8voSemestre\Arqui\Final\FERRETERIA\Scripts\01-usuarios.sql

echo Ejecutando 02-productos.sql...
"C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql" -uroot -pusuarios_root_2026 < C:\Users\omkrf\Desktop\8voSemestre\Arqui\Final\FERRETERIA\Scripts\02-productos.sql

echo Ejecutando 03-clientes.sql en PostgreSQL...
"C:\Program Files\PostgreSQL\16\bin\psql" -U postgres -d bdclientes -f C:\Users\omkrf\Desktop\8voSemestre\Arqui\Final\FERRETERIA\Scripts\03-clientes.sql

echo Ejecutando 05-proveedores-auditoria-mongo.js en MongoDB...
mongosh --quiet --eval "db.getSiblingDB('bdproveedores').runCommand({run: '05-proveedores-auditoria-mongo.js'})" C:\Users\omkrf\Desktop\8voSemestre\Arqui\Final\FERRETERIA\Scripts\05-proveedores-auditoria-mongo.js

echo Listo.