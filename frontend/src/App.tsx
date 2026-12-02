import { useState } from "react";
import type { VerifiableCredential } from "@/api/types";
import { ListadoCredenciales } from "@/components/ListadoCredenciales";
import { AltaSocioForm } from "@/components/AltaSocioForm";
import { ResultadoAlta } from "@/components/ResultadoAlta";

// Unión discriminada: la vista "resultado" siempre trae su credencial,
// así es imposible llegar a esa pantalla sin datos.
type Vista =
  | { tipo: "listado" }
  | { tipo: "alta" }
  | { tipo: "resultado"; credencial: VerifiableCredential };

export default function App() {
  const [vista, setVista] = useState<Vista>({ tipo: "listado" });
  const irAlListado = () => setVista({ tipo: "listado" });

  return (
    <main className="mx-auto max-w-5xl px-4 py-8">
      <header className="mb-6">
        <h1 className="text-2xl font-semibold">Credenciales de socios</h1>
        <p className="text-sm text-muted-foreground">Club de Fútbol de Córdoba</p>
      </header>

      {vista.tipo === "listado" && <ListadoCredenciales onNueva={() => setVista({ tipo: "alta" })} />}
      {vista.tipo === "alta" && (
        <AltaSocioForm
          onCreada={(credencial) => setVista({ tipo: "resultado", credencial })}
          onCancelar={irAlListado}
        />
      )}
      {vista.tipo === "resultado" && <ResultadoAlta credencial={vista.credencial} onVolver={irAlListado} />}
    </main>
  );
}