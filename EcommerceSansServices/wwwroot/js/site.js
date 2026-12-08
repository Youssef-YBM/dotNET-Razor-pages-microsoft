// Agrandit l'image cliquée dans la fenêtre de la galerie
const fenetre = document.getElementById('zoom');
if (fenetre) {
    fenetre.addEventListener('show.bs.modal', e => {
        const bouton = e.relatedTarget;
        const image = fenetre.querySelector('img');
        image.src = bouton.querySelector('img').src;
        image.alt = bouton.dataset.nom;
        fenetre.querySelector('.modal-title').textContent = bouton.dataset.nom;
    });
}

// Aperçu de l'image choisie dans le formulaire d'ajout
const choix = document.getElementById('Produit_Image');
if (choix) {
    const apercu = document.getElementById('apercu');
    const afficher = () => apercu.src = '/images/' + choix.value;
    choix.addEventListener('change', afficher);
    afficher();
}
