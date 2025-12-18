import { Contact } from './crmService';

export const exportContactsToCSV = (contacts: Contact[]) => {
  const headers = ['Prénom', 'Nom', 'Email', 'Téléphone', 'Statut', 'Date création'];
  
  const csvData = contacts.map(contact => [
    contact.first_name || '',
    contact.last_name || '',
    contact.email || '',
    contact.phone || '',
    contact.is_active ? 'Actif' : 'Inactif',
    new Date(contact.created_at).toLocaleDateString('fr-FR')
  ]);

  const csvContent = [
    headers.join(','),
    ...csvData.map(row => row.map(cell => `"${cell}"`).join(','))
  ].join('\n');

  const blob = new Blob(['\uFEFF' + csvContent], { type: 'text/csv;charset=utf-8;' });
  const link = document.createElement('a');
  const url = URL.createObjectURL(blob);
  
  link.setAttribute('href', url);
  link.setAttribute('download', `contacts_${new Date().toISOString().split('T')[0]}.csv`);
  link.style.visibility = 'hidden';
  
  document.body.appendChild(link);
  link.click();
  document.body.removeChild(link);
};

export const parseCSVFile = (file: File): Promise<Partial<Contact>[]> => {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    
    reader.onload = (e) => {
      try {
        const text = e.target?.result as string;
        const lines = text.split('\n').filter(line => line.trim());
        
        // Skip header
        const dataLines = lines.slice(1);
        
        const contacts = dataLines.map(line => {
          // Simple CSV parsing (handles quoted fields)
          const values = line.match(/(".*?"|[^,]+)(?=\s*,|\s*$)/g) || [];
          const cleanValues = values.map(v => v.replace(/^"|"$/g, '').trim());
          
          return {
            first_name: cleanValues[0] || '',
            last_name: cleanValues[1] || '',
            email: cleanValues[2] || '',
            phone: cleanValues[3] || '',
            is_active: cleanValues[4]?.toLowerCase() === 'actif'
          };
        }).filter(contact => contact.email); // Only keep contacts with email
        
        resolve(contacts);
      } catch (error) {
        reject(new Error('Erreur lors de la lecture du fichier CSV'));
      }
    };
    
    reader.onerror = () => reject(new Error('Erreur lors de la lecture du fichier'));
    reader.readAsText(file, 'UTF-8');
  });
};
