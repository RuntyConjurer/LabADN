// Sample news data - In a real application, this would come from an API
const newsData = [
    {
        id: 1,
        title: "Nuevo programa de reciclaje en el Distrito Nacional",
        date: "12 de octubre, 2025",
        excerpt: "El ayuntamiento lanza un nuevo programa de reciclaje para promover la sostenibilidad ambiental en la ciudad.",
        image: "images/news1.jpg"
    },
    {
        id: 2,
        title: "Inauguración del nuevo parque central",
        date: "5 de octubre, 2025",
        excerpt: "El alcalde cortó la cinta del nuevo parque que beneficiará a más de 10,000 residentes de la zona.",
        image: "images/news2.jpg"
    },
    {
        id: 3,
        title: "Jornada de limpieza costera",
        date: "28 de septiembre, 2025",
        excerpt: "Únase a nosotros este fin de semana para nuestra jornada de limpieza de playas. Inscríbase ahora.",
        image: "images/news3.jpg"
    },
    {
        id: 4,
        title: "Actualización del sistema de transporte público",
        date: "20 de septiembre, 2025",
        excerpt: "Nuevas rutas y horarios mejorados para el sistema de transporte público a partir del próximo mes.",
        image: "images/news4.jpg"
    }
];

// Load news on page load
document.addEventListener('DOMContentLoaded', function () {
    loadNews();
    setupEventListeners();
});

// Load news into the page
function loadNews() {
    const newsContainer = document.querySelector('.news .row');
    if (!newsContainer) return;

    let newsHTML = '';

    newsData.forEach(news => {
        newsHTML += `
            <div class="col-md-6 col-lg-3 mb-4">
                <div class="news-card h-100">
                    <img src="${news.image}" alt="${news.title}" class="news-img">
                    <div class="news-body">
                        <div class="news-date">${news.date}</div>
                        <h3 class="news-title">${news.title}</h3>
                        <p>${news.excerpt}</p>
                        <a href="#" class="text-primary">Leer más</a>
                    </div>
                </div>
            </div>
        `;
    });

    newsContainer.innerHTML = newsHTML;
}

// Setup event listeners
function setupEventListeners() {
    // Mobile menu toggle (you can add this functionality later)
    const mobileMenuBtn = document.querySelector('.mobile-menu-btn');
    if (mobileMenuBtn) {
        mobileMenuBtn.addEventListener('click', toggleMobileMenu);
    }

    // Search functionality (placeholder)
    const searchBox = document.querySelector('.search-box');
    if (searchBox) {
        searchBox.addEventListener('click', function () {
            alert('Funcionalidad de búsqueda - Próximamente');
        });
    }
}

// Toggle mobile menu
function toggleMobileMenu() {
    const nav = document.querySelector('.main-nav');
    if (nav) {
        nav.classList.toggle('show');
    }
}

// Smooth scrolling for anchor links
document.querySelectorAll('a[href^="#"]').forEach(anchor => {
    anchor.addEventListener('click', function (e) {
        e.preventDefault();
        const targetId = this.getAttribute('href');
        if (targetId === '#') return;

        const targetElement = document.querySelector(targetId);
        if (targetElement) {
            targetElement.scrollIntoView({
                behavior: 'smooth'
            });
        }
    });
});

// Back to top button
window.addEventListener('scroll', function () {
    const backToTop = document.querySelector('.back-to-top');
    if (backToTop) {
        if (window.pageYOffset > 300) {
            backToTop.classList.add('show');
        } else {
            backToTop.classList.remove('show');
        }
    }
});
