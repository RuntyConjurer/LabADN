// -------------------- CONFIG --------------------
const apiBase = "https://localhost:7259/api";
let authToken = "";
let usuarioId = 0;

// -------------------- AUTH --------------------
async function login() {
    console.log("aasd");
    const username = document.getElementById("user").value;
    const password = document.getElementById("pass").value;

    try {
        const res = await fetch(`${apiBase}/Auth/login`, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ usuario: username, password })
        });

        if (!res.ok) throw new Error("Usuario o contraseña inválido");

        const data = await res.json();
        authToken = data.token;
        usuarioId = data.usuarioId;

        const msg = document.getElementById("loginMsg");
        msg.textContent = `Bienvenido ${data.nombre}`;
        msg.classList.replace("text-danger", "text-success");
    } catch (err) {
        const msg = document.getElementById("loginMsg");
        msg.textContent = err.message;
        msg.classList.replace("text-success", "text-danger");
    }
}

// -------------------- MUESTRAS --------------------
async function getMuestras() {
    if (!authToken) return alert("Debes iniciar sesión primero.");

    const res = await fetch(`${apiBase}/Muestras`, {
        headers: { "Authorization": `Bearer ${authToken}` }
    });
    const data = await res.json();
    console.log(data);
}

async function getMuestrasPorOrden(ordenId) {
    if (!authToken) return alert("Debes iniciar sesión primero.");

    const res = await fetch(`${apiBase}/Muestras/por-orden/${ordenId}`, {
        headers: { "Authorization": `Bearer ${authToken}` }
    });
    const data = await res.json();
    console.log(data);
}

async function crearMuestra(muestra) {
    if (!authToken) return alert("Debes iniciar sesión primero.");

    const res = await fetch(`${apiBase}/Muestras`, {
        method: "POST",
        headers: {
            "Content-Type": "application/json",
            "Authorization": `Bearer ${authToken}`
        },
        body: JSON.stringify(muestra)
    });

    const data = await res.json();
    alert(`Muestra creada: ${JSON.stringify(data)}`);
}

async function getMuestraPorId(id) {
    if (!authToken) return alert("Debes iniciar sesión primero.");

    const res = await fetch(`${apiBase}/Muestras/${id}`, {
        headers: { "Authorization": `Bearer ${authToken}` }
    });
    const data = await res.json();
    console.log(data);
}

// -------------------- ORDENES --------------------
async function crearOrden(pacienteId, items) {
    if (!authToken) return alert("Debes iniciar sesión primero.");

    const res = await fetch(`${apiBase}/Ordenes`, {
        method: "POST",
        headers: {
            "Content-Type": "application/json",
            "Authorization": `Bearer ${authToken}`
        },
        body: JSON.stringify({ pacienteId, usuarioId, items })
    });

    const data = await res.json();
    alert(`Orden creada: ${JSON.stringify(data)}`);
}

async function getOrdenPorId(id) {
    if (!authToken) return alert("Debes iniciar sesión primero.");

    const res = await fetch(`${apiBase}/Ordenes/${id}`, {
        headers: { "Authorization": `Bearer ${authToken}` }
    });
    const data = await res.json();
    console.log(data);
}

async function actualizarEstadoOrden(id, estado) {
    if (!authToken) return alert("Debes iniciar sesión primero.");

    await fetch(`${apiBase}/Ordenes/${id}/estado`, {
        method: "PUT",
        headers: {
            "Content-Type": "application/json",
            "Authorization": `Bearer ${authToken}`
        },
        body: JSON.stringify({ estado })
    });

    alert(`Orden ${id} actualizada a ${estado}`);
}

// -------------------- PACIENTES --------------------
async function buscarPacientes(filtro = "") {
    if (!authToken) return alert("Debes iniciar sesión primero.");

    const res = await fetch(`${apiBase}/Pacientes?filtro=${encodeURIComponent(filtro)}`, {
        headers: { "Authorization": `Bearer ${authToken}` }
    });
    const data = await res.json();
    console.log(data);
}

async function crearPaciente(paciente) {
    if (!authToken) return alert("Debes iniciar sesión primero.");

    const res = await fetch(`${apiBase}/Pacientes`, {
        method: "POST",
        headers: {
            "Content-Type": "application/json",
            "Authorization": `Bearer ${authToken}`
        },
        body: JSON.stringify(paciente)
    });

    const data = await res.json();
    alert(`Paciente creado: ${JSON.stringify(data)}`);
}

async function getPacientePorId(id) {
    if (!authToken) return alert("Debes iniciar sesión primero.");

    const res = await fetch(`${apiBase}/Pacientes/${id}`, {
        headers: { "Authorization": `Bearer ${authToken}` }
    });
    const data = await res.json();
    console.log(data);
}

async function actualizarPaciente(id, paciente) {
    if (!authToken) return alert("Debes iniciar sesión primero.");

    await fetch(`${apiBase}/Pacientes/${id}`, {
        method: "PUT",
        headers: {
            "Content-Type": "application/json",
            "Authorization": `Bearer ${authToken}`
        },
        body: JSON.stringify(paciente)
    });

    alert(`Paciente ${id} actualizado`);
}

async function eliminarPaciente(id) {
    if (!authToken) return alert("Debes iniciar sesión primero.");

    await fetch(`${apiBase}/Pacientes/${id}`, {
        method: "DELETE",
        headers: { "Authorization": `Bearer ${authToken}` }
    });

    alert(`Paciente ${id} eliminado`);
}

// -------------------- PRUEBAS --------------------
async function getPruebas() {
    if (!authToken) return alert("Debes iniciar sesión primero.");

    const res = await fetch(`${apiBase}/Pruebas`, {
        headers: { "Authorization": `Bearer ${authToken}` }
    });
    const data = await res.json();
    console.log(data);
}

async function getPruebaPorId(id) {
    if (!authToken) return alert("Debes iniciar sesión primero.");

    const res = await fetch(`${apiBase}/Pruebas/${id}`, {
        headers: { "Authorization": `Bearer ${authToken}` }
    });
    const data = await res.json();
    console.log(data);
}

async function crearPrueba(prueba) {
    if (!authToken) return alert("Debes iniciar sesión primero.");

    const res = await fetch(`${apiBase}/Pruebas`, {
        method: "POST",
        headers: {
            "Content-Type": "application/json",
            "Authorization": `Bearer ${authToken}`
        },
        body: JSON.stringify(prueba)
    });

    const data = await res.json();
    alert(`Prueba creada: ${JSON.stringify(data)}`);
}

async function actualizarPrueba(id, prueba) {
    if (!authToken) return alert("Debes iniciar sesión primero.");

    await fetch(`${apiBase}/Pruebas/${id}`, {
        method: "PUT",
        headers: {
            "Content-Type": "application/json",
            "Authorization": `Bearer ${authToken}`
        },
        body: JSON.stringify(prueba)
    });

    alert(`Prueba ${id} actualizada`);
}

async function eliminarPrueba(id) {
    if (!authToken) return alert("Debes iniciar sesión primero.");

    await fetch(`${apiBase}/Pruebas/${id}`, {
        method: "DELETE",
        headers: { "Authorization": `Bearer ${authToken}` }
    });

    alert(`Prueba ${id} eliminada`);
}

// -------------------- RESULTADOS --------------------
async function crearResultado(resultado) {
    if (!authToken) return alert("Debes iniciar sesión primero.");

    const res = await fetch(`${apiBase}/Resultados`, {
        method: "POST",
        headers: {
            "Content-Type": "application/json",
            "Authorization": `Bearer ${authToken}`
        },
        body: JSON.stringify(resultado)
    });

    const data = await res.json();
    alert(`Resultado creado: ${JSON.stringify(data)}`);
}

async function getResultadosPorOrden(ordenId) {
    if (!authToken) return alert("Debes iniciar sesión primero.");

    const res = await fetch(`${apiBase}/Resultados/por-orden/${ordenId}`, {
        headers: { "Authorization": `Bearer ${authToken}` }
    });

    const data = await res.json();
    console.log(data);
}

// -------------------- USUARIOS --------------------
async function crearUsuario(usuario) {
    if (!authToken) return alert("Debes iniciar sesión primero.");

    const res = await fetch(`${apiBase}/Usuarios`, {
        method: "POST",
        headers: {
            "Content-Type": "application/json",
            "Authorization": `Bearer ${authToken}`
        },
        body: JSON.stringify(usuario)
    });

    const data = await res.json();
    alert(`Usuario creado: ${JSON.stringify(data)}`);
}

// -------------------- WEATHER (ejemplo) --------------------
async function getWeather() {
    const res = await fetch(`${apiBase}/WeatherForecast`);
    const data = await res.json();
    console.log(data);
}
