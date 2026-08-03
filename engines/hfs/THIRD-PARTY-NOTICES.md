# HFS 3.2.2 — procedencia y avisos

Open Folder redistribuye sin modificaciones el ejecutable de HFS para Windows
x64 publicado por Rejetto.

- Proyecto: https://github.com/rejetto/hfs
- Release: https://github.com/rejetto/hfs/releases/tag/v3.2.2
- Artefacto original: `hfs-windows-x64-3.2.2.zip`
- Fecha de publicación: 2026-07-24
- SHA-256 del ZIP publicado por GitHub:
  `8c6d4aef24df7a7f5bf58bf2bcde52932afcd1cc31b50bdc5d2fb8b02d41c514`
- SHA-256 de `hfs.exe` extraído:
  `0eff0eb6719dd35095296b81e8743ff0c016ebc8f86888fd8c0aa03aa9f692b5`
- Código fuente correspondiente:
  https://github.com/rejetto/hfs/tree/v3.2.2

## Licencia y redistribución

HFS declara la licencia `GPL-3.0` en su `package.json`. El texto íntegro de la
GNU General Public License, versión 3, se conserva junto al ejecutable en
`LICENSE.txt`.

Quien distribuya Open Folder con este binario debe:

1. conservar el aviso de copyright y la licencia GPL-3.0;
2. facilitar el código fuente correspondiente de HFS v3.2.2, incluidas las
   instrucciones necesarias para reconstruirlo, de acuerdo con la GPL-3.0;
3. identificar claramente cualquier modificación futura al motor;
4. no presentar HFS ni sus componentes como software propietario de Open
   Folder.

El ejecutable oficial está empaquetado con Node.js 24 y dependencias de terceros
declaradas por HFS. La lista reproducible y sus versiones se encuentran en el
`package-lock.json` de la etiqueta v3.2.2:

https://github.com/rejetto/hfs/blob/v3.2.2/package-lock.json

Antes de publicar un instalador, el proceso de release de Open Folder debe
generar y revisar el inventario completo de licencias de ese árbol de
dependencias y adjuntar todos los avisos exigidos por ellas. Este archivo no
reemplaza los textos de licencia que correspondan a cada dependencia.
