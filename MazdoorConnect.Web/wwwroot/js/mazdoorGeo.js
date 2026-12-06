window.mazdoorGeo = {
    getPosition: () => new Promise((resolve) => {
        if (!navigator.geolocation) {
            resolve(null);                      // browser support nahi
            return;
        }
        navigator.geolocation.getCurrentPosition(
            pos => resolve({
                latitude: pos.coords.latitude,
                longitude: pos.coords.longitude
            }),
            () => resolve(null),                // permission deny ya error
            { enableHighAccuracy: true, timeout: 10000 }
        );
    })
};