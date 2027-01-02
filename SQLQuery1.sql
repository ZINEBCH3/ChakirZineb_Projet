INSERT INTO Classes (Nom) VALUES ('DEV102');

INSERT INTO ClasseMatieres (ClasseId, MatiereId)
SELECT c.Id, m.Id
FROM Classes c CROSS JOIN Matieres m
WHERE c.Nom = 'DEV102';


INSERT INTO Classes (Nom) VALUES ('DEV103');

INSERT INTO ClasseMatieres (ClasseId, MatiereId)
SELECT c.Id, m.Id
FROM Classes c CROSS JOIN Matieres m
WHERE c.Nom = 'DEV103';
INSERT INTO Classes (Nom) VALUES ('DEV104');

INSERT INTO ClasseMatieres (ClasseId, MatiereId)
SELECT c.Id, m.Id
FROM Classes c CROSS JOIN Matieres m
WHERE c.Nom = 'DEV104';


SELECT * FROM Classes ORDER BY Nom;



INSERT INTO Matieres (Code, Titre, Credits, Coefficient)
SELECT v.Code, v.Titre, v.Credits, v.Coefficient
FROM (VALUES
    ('WEB201', 'Web Development', 3, 3),
    ('NET202', '.NET Programming', 4, 3),
    ('JAV203', 'Java Programming', 3, 3),
    ('ALG102', 'Algorithms', 3, 3),
    ('NET301', 'Computer Networks', 3, 2),
    ('SYS201', 'Operating Systems', 3, 2),
    ('SEC302', 'Cybersecurity', 3, 2),
    ('AI401',  'Artificial Intelligence', 4, 3),
    ('ENG101', 'English', 2, 1),
    ('COM101', 'Communication', 2, 1)
) AS v(Code, Titre, Credits, Coefficient)
WHERE NOT EXISTS (SELECT 1 FROM Matieres m WHERE m.Code = v.Code);

INSERT INTO ClasseMatieres (ClasseId, MatiereId)
SELECT c.Id, m.Id
FROM Classes c CROSS JOIN Matieres m
WHERE NOT EXISTS (SELECT 1 FROM ClasseMatieres x
                  WHERE x.ClasseId = c.Id AND x.MatiereId = m.Id);