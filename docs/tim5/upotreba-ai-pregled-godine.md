# Upotreba AI: pregled akademske godine (ST-004)
- Alat: Claude (razgovor).
- Za šta: predlog metode ListByYearAsync, handlera, tekstualnog prikaza i testova.
- Šta sam ja radio: ručno ubacio kod, build, pokretanje testova, commit, review.
- Greške AI-ja koje sam uočio i ispravio: test fajl je koristio Domain.Common.Result i pao na CS0234 (sukob sa Tests.Domain), ispravljeno dodavanjem using Domain.Common; predložena komanda Tests.exe više ne postoji, koristim dotnet test.
- Pravilo: na odbrani AI ne koristim.