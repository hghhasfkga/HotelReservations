/* Hôtel Reservation — interactions vanilla JS (aucune dépendance) */
(function () {
    'use strict';

    var header = document.getElementById('siteHeader');
    var toggle = document.getElementById('navToggle');
    var nav = document.getElementById('siteNav');

    function onScroll() {
        if (!header) {
            return;
        }
        header.classList.toggle('is-scrolled', window.scrollY > 8);
    }

    onScroll();
    window.addEventListener('scroll', onScroll, { passive: true });

    if (toggle && nav) {
        var setOpen = function (open) {
            toggle.setAttribute('aria-expanded', String(open));
            toggle.setAttribute('aria-label', open ? 'Fermer le menu' : 'Ouvrir le menu');
            nav.classList.toggle('is-open', open);
            document.body.classList.toggle('nav-open', open);
        };

        toggle.addEventListener('click', function () {
            setOpen(toggle.getAttribute('aria-expanded') !== 'true');
        });

        nav.querySelectorAll('a').forEach(function (link) {
            link.addEventListener('click', function () {
                setOpen(false);
            });
        });

        document.addEventListener('keydown', function (event) {
            if (event.key === 'Escape') {
                setOpen(false);
            }
        });

        window.addEventListener('resize', function () {
            if (window.innerWidth > 980) {
                setOpen(false);
            }
        });
    }

    // Garde-fou sur les dates : le départ ne peut pas précéder l'arrivée.
    var checkIn = document.querySelector('input[name="CheckIn"]');
    var checkOut = document.querySelector('input[name="CheckOut"]');
    if (checkIn && checkOut) {
        var syncDates = function () {
            if (!checkIn.value) {
                return;
            }
            checkOut.min = checkIn.value;
            if (checkOut.value && checkOut.value < checkIn.value) {
                checkOut.value = checkIn.value;
            }
        };

        checkIn.addEventListener('change', syncDates);
        syncDates();
    }

    // Apparition douce des sections au défilement.
    var revealItems = document.querySelectorAll('[data-reveal]');
    if (revealItems.length) {
        if ('IntersectionObserver' in window) {
            var observer = new IntersectionObserver(function (entries) {
                entries.forEach(function (entry) {
                    if (entry.isIntersecting) {
                        entry.target.classList.add('is-visible');
                        observer.unobserve(entry.target);
                    }
                });
            }, { threshold: 0.12, rootMargin: '0px 0px -40px 0px' });

            revealItems.forEach(function (item) {
                observer.observe(item);
            });
        } else {
            revealItems.forEach(function (item) {
                item.classList.add('is-visible');
            });
        }
    }
})();
