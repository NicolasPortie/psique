// Renderiza quadros avulsos para conferência visual.
// Uso: node scripts/quadros.mjs <pastaDeSaida> cena:quadro [cena:quadro ...]
import { bundle } from "@remotion/bundler";
import { renderStill, selectComposition } from "@remotion/renderer";
import { mkdirSync } from "node:fs";
import path from "node:path";

const [saida, ...pedidos] = process.argv.slice(2);
mkdirSync(saida, { recursive: true });
const pacote = await bundle({ entryPoint: path.resolve("src/index.ts") });

for (const pedido of pedidos) {
  const [id, quadro] = pedido.split(":");
  const composicao = await selectComposition({ serveUrl: pacote, id: id === "Divulgacao" ? id : `Cena-${id}` });
  const arquivo = path.join(saida, `${id}-${quadro}.png`);
  await renderStill({ composition: composicao, serveUrl: pacote, frame: Number(quadro), output: arquivo });
  console.log(arquivo);
}
