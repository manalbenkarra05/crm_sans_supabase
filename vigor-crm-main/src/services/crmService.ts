import api from '@/lib/api';

// Types
export interface Contact {
  id: string;
  first_name: string;
  last_name: string;
  email: string;
  phone?: string;
  company?: string;
  address_line1?: string;
  address_line2?: string;
  city?: string;
  postal_code?: string;
  country?: string;
  notes?: string;
  is_active: boolean;
  password_hash?: string;
  created_at: string;
  updated_at: string;
}

export interface Interaction {
  id: string;
  subject?: string;
  content?: string;
  occurred_at: string;
  created_by: string;
  group_id?: string;
  created_at: string;
  updated_at: string;
  interaction_type_link?: {
    interaction_type: {
      code: string;
      label: string;
    };
  }[];
  app_user?: {
    first_name: string;
    last_name: string;
  };
}

export interface Opportunity {
  id: string;
  title: string;
  description?: string;
  status: string;
  priority: string;
  assignee_id?: string;
  created_by: string;
  due_date?: string;
  completed_at?: string;
  created_at: string;
  updated_at: string;
  assignee?: {
    first_name: string;
    last_name: string;
  };
  creator?: {
    first_name: string;
    last_name: string;
  };
}

export interface Group {
  id: string;
  name: string;
  description?: string;
  visibility: string;
  created_by: string;
  created_at: string;
  updated_at: string;
  group_member?: {
    user_id: string;
    role_in_group: string;
    app_user: {
      first_name: string;
      last_name: string;
      email: string;
    };
  }[];
}

export interface Message {
  id: string;
  body: string;
  author_id: string;
  group_id?: string;
  interaction_id?: string;
  reply_to_message_id?: string;
  created_at: string;
  app_user?: {
    first_name: string;
    last_name: string;
  };
}

// Helper function to map API contact to frontend format
const mapContact = (item: any): Contact => {
  if (!item) return {
    id: '',
    first_name: '',
    last_name: '',
    email: '',
    is_active: true,
    created_at: new Date().toISOString(),
    updated_at: new Date().toISOString(),
  };

  // Handle both PascalCase (from API) and snake_case (from frontend)
  const id = item.id || item.Id || '';
  const firstName = item.first_name || item.firstName || item.FirstName || '';
  const lastName = item.last_name || item.lastName || item.LastName || '';
  const email = item.email || item.Email || '';
  const phone = item.phone || item.Phone || undefined;
  const isActive = item.is_active !== undefined 
    ? item.is_active 
    : (item.isActive !== undefined 
      ? item.isActive 
      : (item.IsActive !== undefined ? item.IsActive : true));
  
  // Handle dates - API might return strings or Date objects
  let createdAt = new Date().toISOString();
  if (item.created_at) createdAt = new Date(item.created_at).toISOString();
  else if (item.createdAt) createdAt = new Date(item.createdAt).toISOString();
  else if (item.CreatedAt) createdAt = new Date(item.CreatedAt).toISOString();
  
  let updatedAt = new Date().toISOString();
  if (item.updated_at) updatedAt = new Date(item.updated_at).toISOString();
  else if (item.updatedAt) updatedAt = new Date(item.updatedAt).toISOString();
  else if (item.UpdatedAt) updatedAt = new Date(item.UpdatedAt).toISOString();

  return {
    id: String(id),
    first_name: firstName,
    last_name: lastName,
    email: email,
    phone: phone,
    is_active: isActive,
    created_at: createdAt,
    updated_at: updatedAt,
  };
};

// Contacts Service
export const contactsService = {
  async getAll(): Promise<Contact[]> {
    const res = await api.get<any>('/contacts');
    let contacts: any[] = [];
    
    // Handle both paginated response and direct array
    if (Array.isArray(res.data)) {
      contacts = res.data;
    } else if (res.data && typeof res.data === 'object' && 'items' in res.data) {
      // If it's a paginated response, extract items
      contacts = res.data.items || [];
    }
    
    // Map all contacts to ensure consistent format
    return contacts.map(mapContact);
  },

  async create(contact: Omit<Contact, 'id' | 'created_at' | 'updated_at'>): Promise<Contact> {
    // Convert snake_case to PascalCase for API
    const apiData: any = {
      FirstName: contact.first_name,
      LastName: contact.last_name,
      Email: contact.email,
      Phone: contact.phone || null,
    };
    
    // Add optional fields if they exist
    if (contact.company) apiData.Company = contact.company;
    if (contact.address_line1) apiData.AddressLine1 = contact.address_line1;
    if (contact.address_line2) apiData.AddressLine2 = contact.address_line2;
    if (contact.city) apiData.City = contact.city;
    if (contact.postal_code) apiData.PostalCode = contact.postal_code;
    if (contact.country) apiData.Country = contact.country;
    if (contact.notes) apiData.Notes = contact.notes;
    
    const res = await api.post<any>('/contacts', apiData);
    return mapContact(res.data);
  },

  async update(id: string, updates: Partial<Contact>): Promise<Contact> {
    // Convert snake_case to PascalCase for API
    const apiData: any = {};
    if (updates.first_name !== undefined) apiData.FirstName = updates.first_name;
    if (updates.last_name !== undefined) apiData.LastName = updates.last_name;
    if (updates.email !== undefined) apiData.Email = updates.email;
    if (updates.phone !== undefined) apiData.Phone = updates.phone;
    if (updates.is_active !== undefined) apiData.IsActive = updates.is_active;
    
    const res = await api.put<any>(`/contacts/${id}`, apiData);
    return mapContact(res.data);
  },

  async delete(id: string): Promise<void> {
    await api.delete(`/contacts/${id}`);
  }
};

// Interactions Service
export const interactionsService = {
  async getAll(): Promise<Interaction[]> {
    const res = await api.get<Interaction[]>('/interactions');
    return res.data || [];
  },

  async create(interaction: {
    subject?: string;
    content?: string;
    occurred_at?: string;
    group_id?: string;
    interaction_type_id?: string;
  }): Promise<Interaction> {
    const res = await api.post<Interaction>('/interactions', interaction);
    return res.data;
  }
};

// Helper function to map API objective to frontend format
const mapOpportunity = (item: any): Opportunity => {
  if (!item) return {
    id: '',
    title: '',
    status: 'todo',
    priority: 'medium',
    created_at: new Date().toISOString(),
    updated_at: new Date().toISOString(),
  };

  // Handle both PascalCase (from API) and snake_case (from frontend)
  const id = item.id || item.Id || '';
  const title = item.title || item.Title || '';
  const description = item.description || item.Description || undefined;
  const status = item.status || item.Status || 'todo';
  const priority = item.priority || item.Priority || 'medium';
  const assigneeId = item.assigneeId || item.assignee_id || item.AssigneeId || undefined;
  const createdBy = item.createdBy || item.created_by || item.CreatedBy || '';
  const dueDate = item.dueDate || item.due_date || item.DueDate || undefined;
  
  // Handle dates
  let createdAt = new Date().toISOString();
  if (item.createdAt) createdAt = new Date(item.createdAt).toISOString();
  else if (item.created_at) createdAt = new Date(item.created_at).toISOString();
  else if (item.CreatedAt) createdAt = new Date(item.CreatedAt).toISOString();
  
  let updatedAt = new Date().toISOString();
  if (item.updatedAt) updatedAt = new Date(item.updatedAt).toISOString();
  else if (item.updated_at) updatedAt = new Date(item.updated_at).toISOString();
  else if (item.UpdatedAt) updatedAt = new Date(item.UpdatedAt).toISOString();

  let completedAt = undefined;
  if (item.completedAt) completedAt = new Date(item.completedAt).toISOString();
  else if (item.completed_at) completedAt = new Date(item.completed_at).toISOString();
  else if (item.CompletedAt) completedAt = new Date(item.CompletedAt).toISOString();

  // Map assignee info from ObjectiveListItem DTO
  const assigneeFirstName = item.assigneeFirstName || item.assignee_first_name || item.AssigneeFirstName || undefined;
  const assigneeLastName = item.assigneeLastName || item.assignee_last_name || item.AssigneeLastName || undefined;

  // Map creator info from ObjectiveListItem DTO
  const creatorFirstName = item.creatorFirstName || item.creator_first_name || item.CreatorFirstName || undefined;
  const creatorLastName = item.creatorLastName || item.creator_last_name || item.CreatorLastName || undefined;

  return {
    id: String(id),
    title: title,
    description: description,
    status: status,
    priority: priority,
    assignee_id: assigneeId ? String(assigneeId) : undefined,
    created_by: String(createdBy),
    due_date: dueDate ? (typeof dueDate === 'string' ? dueDate : new Date(dueDate).toISOString().split('T')[0]) : undefined,
    created_at: createdAt,
    updated_at: updatedAt,
    completed_at: completedAt,
    assignee: assigneeFirstName || assigneeLastName ? {
      first_name: assigneeFirstName || '',
      last_name: assigneeLastName || '',
    } : undefined,
    creator: creatorFirstName || creatorLastName ? {
      first_name: creatorFirstName || '',
      last_name: creatorLastName || '',
    } : undefined,
  };
};

// Opportunities Service
export const opportunitiesService = {
  async getAll(): Promise<Opportunity[]> {
    const res = await api.get<any>('/objectives');
    let opportunities: any[] = [];
    
    // Handle both paginated response and direct array
    if (Array.isArray(res.data)) {
      opportunities = res.data;
    } else if (res.data && typeof res.data === 'object' && 'items' in res.data) {
      // If it's a paginated response, extract items
      opportunities = res.data.items || [];
    }
    
    // Map all opportunities to ensure consistent format
    return opportunities.map(mapOpportunity);
  },

  async create(opportunity: {
    title: string;
    description?: string;
    status?: 'todo' | 'in_progress' | 'completed' | 'cancelled';
    priority?: 'low' | 'medium' | 'high';
    assignee_id?: string;
    due_date?: string;
  }): Promise<Opportunity> {
    // Convert snake_case to PascalCase for API
    const apiData: any = {
      Title: opportunity.title,
      Description: opportunity.description || null,
      Status: opportunity.status || 'todo',
      Priority: opportunity.priority || 'medium',
    };
    if (opportunity.assignee_id) apiData.AssigneeId = opportunity.assignee_id;
    if (opportunity.due_date) apiData.DueDate = opportunity.due_date;
    
    const res = await api.post<any>('/objectives', apiData);
    return mapOpportunity(res.data);
  },

  async update(id: string, updates: Partial<Opportunity>): Promise<Opportunity> {
    // Convert snake_case to PascalCase for API
    const apiData: any = {};
    if (updates.title !== undefined) apiData.Title = updates.title;
    if (updates.description !== undefined) apiData.Description = updates.description;
    if (updates.status !== undefined) apiData.Status = updates.status;
    if (updates.priority !== undefined) apiData.Priority = updates.priority;
    if (updates.assignee_id !== undefined) apiData.AssigneeId = updates.assignee_id || null;
    if (updates.due_date !== undefined) apiData.DueDate = updates.due_date || null;
    
    const res = await api.put<any>(`/objectives/${id}`, apiData);
    return mapOpportunity(res.data);
  },

  async delete(id: string): Promise<void> {
    await api.delete(`/objectives/${id}`);
  }
};

// Groups Service
export const groupsService = {
  async getAll(): Promise<Group[]> {
    const res = await api.get<Group[]>('/groups');
    return res.data || [];
  },

  async create(group: {
    name: string;
    description?: string;
    visibility?: 'private' | 'public';
  }): Promise<Group> {
    const res = await api.post<Group>('/groups', group);
    return res.data;
  }
};

// Messages Service
export const messagesService = {
  async getByGroup(groupId: string): Promise<Message[]> {
    const res = await api.get<Message[]>(`/groups/${groupId}/messages`);
    return res.data || [];
  },

  async getByInteraction(interactionId: string): Promise<Message[]> {
    const res = await api.get<Message[]>(`/interactions/${interactionId}/messages`);
    return res.data || [];
  },

  async create(message: {
    body: string;
    group_id?: string;
    interaction_id?: string;
    reply_to_message_id?: string;
  }): Promise<Message> {
    const res = await api.post<Message>('/messages', message);
    return res.data;
  }
};

// Dashboard Service
export const dashboardService = {
  async getStats(): Promise<{
    totalContacts: number;
    totalInteractions: number;
    totalOpportunities: number;
    completedOpportunities: number;
  }> {
    const res = await api.get<{
      totalContacts: number;
      totalInteractions: number;
      totalOpportunities: number;
      completedOpportunities: number;
    }>('/dashboard/stats');

    return res.data;
  }
};