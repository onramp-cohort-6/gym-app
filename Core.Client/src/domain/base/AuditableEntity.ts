import { BaseEntity } from './BaseEntity'
import IAuditableEntity from '../interfaces/IAuditableEntity'

export abstract class AuditableEntity
    extends BaseEntity
    implements IAuditableEntity
{
    createdAt: string
    createdBy: string
    lastModifiedAt: string | null
    lastModifiedBy: string | null

    constructor(
        id: string,
        createdAt: string,
        createdBy: string,
        lastModifiedAt: string | null = null,
        lastModifiedBy: string | null = null,
    ) {
        super(id)
        this.createdAt = createdAt
        this.createdBy = createdBy
        this.lastModifiedAt = lastModifiedAt
        this.lastModifiedBy = lastModifiedBy
    }
}
